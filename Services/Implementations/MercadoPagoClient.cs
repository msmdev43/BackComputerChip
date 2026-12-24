using computerChip.DTOs.Responses;
using computerChip.Models;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace computerChip.Services.Implementations;

public sealed class MercadoPagoClient(HttpClient http, IConfiguration config)
{
    private string Setting(string key) => config["MercadoPago:" + key]?.Trim() ?? "";
    private string Front => Setting("FrontUrl").TrimEnd('/');
    private bool Live => Setting("Live").Equals("true", StringComparison.OrdinalIgnoreCase);
    public bool Ready => Setting("AccessToken").Length > 0 && Setting("WebhookSecret").Length > 0
        && long.TryParse(Setting("CollectorId"), out var id) && id > 0
        && Uri.TryCreate(Front, UriKind.Absolute, out var url) && url.Scheme == "https"
        && url.Query == "" && url.Fragment == "" && url.UserInfo == "";
    public bool IsLive => Live;

    public bool Signed(HttpRequest request, string id)
    {
        if (!Ready || !long.TryParse(id, out var number) || number <= 0 || number.ToString() != id) return false;
        var rid = request.Headers["x-request-id"].ToString();
        var pairs = request.Headers["x-signature"].ToString().Split(',')
            .Select(x => x.Trim().Split('=', 2)).Where(x => x.Length == 2).ToList();
        var ts = pairs.FirstOrDefault(x => x[0] == "ts")?[1];
        if (string.IsNullOrWhiteSpace(rid) || !long.TryParse(ts, out _)) return false;
        var manifest = $"id:{id};request-id:{rid};ts:{ts};";
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(Setting("WebhookSecret")),
            Encoding.UTF8.GetBytes(manifest));
        return pairs.Any(x => x[0] == "v1" && x[1].Length == 64 && x[1].All(Uri.IsHexDigit)
            && CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(x[1])));
    }

    private async Task<JsonElement> Send(HttpMethod method, string path, object? body = null, string? key = null)
    {
        using var req = new HttpRequestMessage(method, path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Setting("AccessToken"));
        if (body != null) req.Content = JsonContent.Create(body);
        if (key != null) req.Headers.Add("X-Idempotency-Key", key);
        using var response = await http.SendAsync(req);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public async Task<MercadoPagoPreferenceResponse> Preference(
    Pedidos order,
    string idempotencyKey)
    {
        var back = $"{Front}/mis-pedidos?pedido={order.id}";

        var result = await Send(
            HttpMethod.Post,
            "checkout/preferences",
            new
            {
                items = new[]
                {
                new
                {
                    id = order.id.ToString(),
                    title = $"ComputerChip · Pedido CC-{order.id:D6}",
                    quantity = 1,
                    currency_id = "ARS",
                    unit_price = order.total
                }
                },
                external_reference = order.PagoReferencia,
                expires = true,
                expiration_date_from = DateTimeOffset.UtcNow
                    .AddMinutes(-1)
                    .ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz"),
                expiration_date_to = new DateTimeOffset(DateTime.SpecifyKind(order.PagoExpiraUtc!.Value, DateTimeKind.Utc))
                    .ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz"),
                back_urls = new
                {
                    success = back,
                    failure = back,
                    pending = back
                },
                auto_return = "approved"
            },
            idempotencyKey
        );

        if (result.GetProperty("collector_id").ToString() != Setting("CollectorId"))
            throw new HttpRequestException("Cuenta de cobro incorrecta.");

        var preferenceId = result.GetProperty("id").GetString();
        if (string.IsNullOrWhiteSpace(preferenceId))
            throw new HttpRequestException("Falta el identificador de la preferencia.");

        var initPoint = result.GetProperty("init_point").GetString();
        var sandboxInitPoint = result.TryGetProperty("sandbox_init_point", out var sandbox)
            ? sandbox.GetString()
            : null;

        var checkoutUrl = Live ? initPoint : sandboxInitPoint;

        ValidarUrlCheckout(checkoutUrl);

        return new MercadoPagoPreferenceResponse
        {
            PreferenceId = preferenceId,
            InitPoint = initPoint ?? string.Empty,
            SandboxInitPoint = sandboxInitPoint ?? string.Empty,
            CheckoutUrl = checkoutUrl!
        };
    }

    private static void ValidarUrlCheckout(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || uri.Host is not (
                "www.mercadopago.com.ar"
                or "www.mercadopago.com"
                or "sandbox.mercadopago.com"
                or "sandbox.mercadopago.com.ar"))
        {
            throw new HttpRequestException("Destino de pago incorrecto.");
        }
    }

    public Task<JsonElement> Payment(string id) => Send(HttpMethod.Get, $"v1/payments/{id}");
    public Task<JsonElement> Refund(Pedidos order) => Send(HttpMethod.Post,
        $"v1/payments/{order.PagoId}/refunds", new { }, $"cc-full-{order.PagoId}");

    public bool Matches(JsonElement payment, Pedidos order, string id) =>
        payment.GetProperty("id").ToString() == id &&
        payment.GetProperty("external_reference").GetString() == order.PagoReferencia &&
        payment.GetProperty("collector_id").ToString() == Setting("CollectorId") &&
        payment.GetProperty("live_mode").GetBoolean() == Live &&
        payment.GetProperty("currency_id").GetString() == "ARS" &&
        payment.GetProperty("transaction_amount").GetDecimal() == order.total;
}
