using computerChip.Data;
using computerChip.Extensions;
using computerChip.Models;
using computerChip.Models.Enum;
using computerChip.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace computerChip.Controllers
{

    [ApiController, Authorize, Route("api/Pagos")]
    public class PagosController(
        AppDbContext db,
        MercadoPagoClient mp,
        IMercadoPagoService mercadoPago,
        ILogger<PagosController> log) : ControllerBase
    {
        private IActionResult Unavailable() => StatusCode(503, new { error = "El pago en línea no está disponible por el momento. Volvé a consultar en Mis pedidos." });
        private IActionResult Changed() => Conflict(new { error = "El pedido cambió. Actualizá el detalle antes de continuar." });

        private async Task<bool> Save(Pedidos order)
        {
            order.PagoRevision = Guid.NewGuid().ToString("N");
            order.updatedAt = DateTime.Now;
            try { await db.SaveChangesAsync(); return true; }
            catch (DbUpdateConcurrencyException) { return false; }
        }

        [HttpGet("disponible")]
        public IActionResult Available() => Ok(new { disponible = mp.Ready });

        [Authorize(Roles = "Cliente"), HttpPost("{id:int}/checkout")]
        public async Task<IActionResult> Checkout(int id)
        {
            var order = await db.Pedidos.FindAsync(id);

            if (order == null || order.UsuarioId != User.GetUserId())
                return NotFound();

            if (!mp.Ready)
                return Unavailable();

            if (order.estado is not (EstadoPedido.PENDIENTE or EstadoPedido.CONFIRMADO) ||
                order.total <= 0 ||
                order.SolicitudCancelacion != null ||
                order.estadoPago is not ("POR_PAGAR" or "NO_SOLICITADO" or "RECHAZADO"))
            {
                return Changed();
            }

            try
            {
                var checkout = await mercadoPago.CrearCheckoutAsync(order);

                return Ok(new
                {
                    url = checkout.UrlPago,
                    preferenceId = checkout.PreferenciaId
                });
            }
            catch (DbUpdateException)
            {
                return Changed();
            }
            catch (CheckoutConflictException e)
            {
                return Conflict(new { error = e.Message });
            }
            catch (InvalidOperationException)
            {
                return Unavailable();
            }
            catch (Exception e) when (
                e is HttpRequestException or
                TaskCanceledException or
                JsonException or
                KeyNotFoundException)
            {
                log.LogWarning(
                    "No se pudo preparar el checkout del pedido {Id}: {Type}",
                    id,
                    e.GetType().Name);

                return Unavailable();
            }
        }

        [Authorize(Roles = "Cliente"), HttpPost("{id:int}/cancelacion")]
        public async Task<IActionResult> RequestCancellation(int id)
        {
            var order = await db.Pedidos.FindAsync(id);
            if (order == null || order.UsuarioId != User.GetUserId()) return NotFound();
            if (order.estado == EstadoPedido.CANCELADO || order.SolicitudCancelacion != null) return NoContent();
            if ((order.estado is EstadoPedido.PENDIENTE or EstadoPedido.CONFIRMADO)
                && order.estadoPago is "POR_PAGAR" or "NO_SOLICITADO" or "RECHAZADO")
            {
                order.estado = EstadoPedido.CANCELADO;
                order.estadoPago = "CANCELADO";
            }
            else order.SolicitudCancelacion = "SOLICITADA";
            if (!await Save(order)) return Changed();
            return NoContent();
        }

        public record Tracking(string? Texto);

        [Authorize(Roles = "Admin"), HttpPut("{id:int}/seguimiento")]
        public async Task<IActionResult> Track(int id, Tracking input)
        {
            var order = await db.Pedidos.FindAsync(id);
            if (order == null) return NotFound();
            if (order.estado is not (EstadoPedido.CONFIRMADO or EstadoPedido.ENVIADO)
                || order.estadoPago != "APROBADO" || order.SolicitudCancelacion != null) return Changed();
            if (input.Texto?.Length > 180) return BadRequest();
            order.Seguimiento = input.Texto?.Trim();
            if (!await Save(order)) return Changed();
            return NoContent();
        }

        [Authorize(Roles = "Admin"), HttpPost("{id:int}/reembolso")]
        public async Task<IActionResult> Refund(int id)
        {
            var order = await db.Pedidos.FindAsync(id);

            if (order == null)
                return NotFound();

            if (!mp.Ready)
                return Unavailable();

            if (order.estadoPago == "REEMBOLSADO")
                return NoContent();

            if (order.SolicitudCancelacion == "PAGO_DUPLICADO")
            {
                return Conflict(new
                {
                    error = "Revisá ambos cobros en Mercado Pago antes de devolver."
                });
            }

            if (order.PagoId == null ||
                order.estadoPago is not ("APROBADO" or "REEMBOLSANDO"))
            {
                return Changed();
            }

            var intento = await db.MercadoPagoPedidos
                .FirstOrDefaultAsync(x => x.PaymentId == order.PagoId);

            if (intento == null)
            {
                log.LogError(
                    "No se encontró el intento de Mercado Pago para el pago {PaymentId} del pedido {OrderId}.",
                    order.PagoId,
                    order.id);

                return Changed();
            }

            try
            {
                var payment = await mp.Payment(order.PagoId);

                if (!mp.Matches(payment, order, order.PagoId))
                    return Changed();

                if (payment.GetProperty("status").GetString() == "refunded")
                    return await Apply(order, intento, payment);

                if (payment.GetProperty("status").GetString() != "approved" ||
                    Refunded(payment) != 0)
                {
                    return Changed();
                }

                if (order.estadoPago != "REEMBOLSANDO")
                {
                    order.estadoPago = "REEMBOLSANDO";

                    if (!await Save(order))
                        return Changed();
                }

                // Todos los reintentos del mismo pago utilizan la misma clave.
                await mp.Refund(order);

                return Accepted();
            }
            catch (Exception e) when (
                e is HttpRequestException or
                TaskCanceledException or
                JsonException or
                KeyNotFoundException)
            {
                log.LogWarning(
                    "Error al solicitar el reembolso del pedido {OrderId}: {Type}",
                    id,
                    e.GetType().Name);

                return StatusCode(503, new
                {
                    error = "Verificá el reembolso en Mercado Pago antes de reintentar. No se confirmó la devolución."
                });
            }
        }

        [AllowAnonymous, HttpPost("webhook")]
        public async Task<IActionResult> Webhook()
        {
            var id = Request.Query["data.id"].ToString();

            if (!mp.Signed(Request, id))
                return Unauthorized();

            if (Request.Query["type"] != "payment")
                return Ok();

            try
            {
                var payment = await mp.Payment(id);

                if (!payment.TryGetProperty("external_reference", out var reference))
                    return Ok();

                var key = reference.GetString();

                if (string.IsNullOrWhiteSpace(key))
                    return Ok();

                var intento = await db.MercadoPagoPedidos
                    .FirstOrDefaultAsync(x => x.ExternalReference == key);

                if (intento == null)
                    return Ok();

                var order = await db.Pedidos
                    .FirstOrDefaultAsync(x => x.id == intento.PedidoId);

                if (order == null || order.PagoReferencia != key)
                    return Ok();

                if (!mp.Matches(payment, order, id))
                {
                    log.LogError(
                        "No coincide importe, cuenta, moneda o entorno para el pago {PaymentId}, pedido {OrderId}.",
                        id,
                        order.id);

                    return Ok();
                }

                return await Apply(order, intento, payment);
            }
            catch (Exception e) when (
                e is HttpRequestException or
                TaskCanceledException or
                JsonException or
                KeyNotFoundException)
            {
                log.LogWarning(
                    "Error procesando webhook de Mercado Pago: {Type}",
                    e.GetType().Name);

                return StatusCode(503);
            }
        }

        private static decimal Refunded(JsonElement value) =>
            value.TryGetProperty("transaction_amount_refunded", out var amount) && amount.ValueKind == JsonValueKind.Number
                ? amount.GetDecimal() : 0m;

        private async Task<IActionResult> Apply(
    Pedidos order,
    MercadoPagoPedido intento,
    JsonElement payment)
        {
            var id = payment.GetProperty("id").ToString();
            var status = payment.GetProperty("status").GetString();

            if (string.IsNullOrWhiteSpace(id) ||
                string.IsNullOrWhiteSpace(status))
            {
                return Ok();
            }

            if (intento.PedidoId != order.id ||
                intento.ExternalReference != order.PagoReferencia)
            {
                log.LogError(
                    "El intento de Mercado Pago no coincide con el pedido {OrderId}.",
                    order.id);

                return Ok();
            }

            // Evitar que un segundo pago reemplace el pago original.
            if (order.PagoId != null &&
                order.PagoId != id &&
                !(order.estadoPago == "EN_PROCESO" && status == "approved"))
            {
                if (status == "approved")
                {
                    log.LogCritical(
                        "Segundo pago {PaymentId} para pedido {OrderId}. Revisar en Mercado Pago.",
                        id,
                        order.id);

                    if (order.SolicitudCancelacion == null)
                    {
                        order.SolicitudCancelacion = "PAGO_DUPLICADO";

                        intento.PaymentId = id;
                        intento.Estado = "DUPLICATE";
                        intento.EstadoDetalle = "Segundo pago aprobado para el pedido.";
                        intento.FechaActualizacion = DateTime.UtcNow;

                        if (!await Save(order))
                            return StatusCode(503);
                    }
                }

                return Ok();
            }

            if (order.estadoPago is "REEMBOLSADO" or "CONTRACARGO")
                return Ok();

            var before = (
                order.estadoPago,
                order.PagoId,
                order.estado,
                order.SolicitudCancelacion,
                intento.PaymentId,
                intento.Estado
            );

            var refunded = Refunded(payment);

            switch (status)
            {
                case "refunded":

                    order.PagoId = id;
                    order.estadoPago = "REEMBOLSADO";
                    order.estado = EstadoPedido.CANCELADO;
                    order.SolicitudCancelacion = null;

                    intento.PaymentId = id;
                    intento.Estado = "REFUNDED";
                    intento.EstadoDetalle = "Pago reembolsado";
                    intento.FechaAprobacion ??= DateTime.UtcNow;

                    break;

                case "charged_back":

                    order.PagoId = id;
                    order.estadoPago = "CONTRACARGO";

                    intento.PaymentId = id;
                    intento.Estado = "CHARGED_BACK";
                    intento.EstadoDetalle = "Pago sujeto a contracargo";

                    break;

                case "in_mediation":

                    order.PagoId = id;
                    order.estadoPago = "EN_REVISION";

                    intento.PaymentId = id;
                    intento.Estado = "IN_MEDIATION";
                    intento.EstadoDetalle = "Pago en mediación";

                    break;

                case "approved":

                    if (order.estadoPago == "REEMBOLSANDO")
                        return Ok();

                    order.PagoId = id;
                    order.estadoPago = refunded > 0
                        ? "REEMBOLSO_PARCIAL"
                        : "APROBADO";

                    if (order.estado == EstadoPedido.CANCELADO)
                        order.SolicitudCancelacion = "PAGO_TARDIO";

                    intento.PaymentId = id;
                    intento.Estado = refunded > 0
                        ? "PARTIALLY_REFUNDED"
                        : "APPROVED";

                    intento.EstadoDetalle = refunded > 0
                        ? "Pago aprobado con reembolso parcial"
                        : "Pago aprobado";

                    intento.FechaAprobacion ??= DateTime.UtcNow;

                    break;

                case "pending":
                case "authorized":
                case "in_process":

                    if (order.PagoId != null ||
                        order.estado == EstadoPedido.CANCELADO)
                    {
                        return Ok();
                    }

                    order.PagoId = id;
                    order.estadoPago = "EN_PROCESO";

                    intento.PaymentId = id;
                    intento.Estado = "PENDING";
                    intento.EstadoDetalle = status;

                    break;

                case "rejected":
                case "cancelled":

                    if (order.estado == EstadoPedido.CANCELADO ||
                        order.estadoPago is not ("EN_PROCESO" or "POR_PAGAR"))
                    {
                        return Ok();
                    }

                    order.PagoId = null;
                    order.estadoPago = "RECHAZADO";

                    intento.PaymentId = id;
                    intento.Estado = status == "rejected"
                        ? "REJECTED"
                        : "CANCELLED";

                    intento.EstadoDetalle = status;

                    if (order.SolicitudCancelacion != null)
                    {
                        order.estado = EstadoPedido.CANCELADO;
                        order.estadoPago = "CANCELADO";
                        order.SolicitudCancelacion = null;
                    }

                    break;

                default:
                    return Ok();
            }

            intento.FechaActualizacion = DateTime.UtcNow;

            var after = (
                order.estadoPago,
                order.PagoId,
                order.estado,
                order.SolicitudCancelacion,
                intento.PaymentId,
                intento.Estado
            );

            if (before == after)
                return Ok();

            if (!await Save(order))
                return StatusCode(503);

            return Ok();
        }
    }
}
