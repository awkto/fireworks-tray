using System.Net.Http.Headers;
using System.Text.Json;
using System.Globalization;

record Billing(string Account, decimal Balance, decimal Spent, decimal Cap)
{
    public string CapText => Cap == 9999999m ? "∞" : Money(Cap);
    public decimal Remaining => Math.Max(0, Math.Min(Balance, Cap - Spent));
    public string UsedPercentage(decimal total)
    {
        if (total <= 0) return "—";
        if (Remaining == 0) return "100%";
        if (Remaining >= total) return "0%";
        var used = total - Remaining;
        if (used * 100 < total) return "<1%";
        return Math.Min(99m, decimal.Round(used * 100 / total, 0,
            MidpointRounding.AwayFromZero)) + "%";
    }

    public int Level(decimal warning) => Remaining == 0 ? 2 : Remaining <= warning ? 1 : 0;
    public static string Money(decimal n) => n.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
    static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        BaseAddress = new Uri("https://api.fireworks.ai/v1/"), Timeout = TimeSpan.FromSeconds(15)
    };

    public static async Task<Billing> Read(string key, string account)
    {
        async Task<JsonElement> Get(string path)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            using var response = await Http.SendAsync(request);
            response.EnsureSuccessStatusCode();
            return JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        }
        if (account == "")
        {
            var accounts = (await Get("accounts")).GetProperty("accounts");
            if (accounts.GetArrayLength() != 1) throw new InvalidOperationException("Enter account ID in Settings");
            account = accounts[0].GetProperty("name").GetString()!.Split('/').Last();
        }
        if (!System.Text.RegularExpressions.Regex.IsMatch(account, @"^[a-zA-Z0-9_-]+$"))
            throw new InvalidOperationException("Check account ID");
        var path = $"accounts/{account}/";
        var money = (await Get(path + "balance")).GetProperty("money");
        var quota = await Get(path + "quotas/monthly-spend-usd");
        if (money.GetProperty("currencyCode").GetString() != "USD") throw new InvalidDataException();
        decimal Number(JsonElement obj, string field) =>
            decimal.Parse(obj.GetProperty(field).ToString(), NumberStyles.Float, CultureInfo.InvariantCulture);
        return new(account, Number(money,"units") + Number(money,"nanos") / 1000000000m,
            Number(quota,"usage"), Number(quota,"value"));
    }
}
