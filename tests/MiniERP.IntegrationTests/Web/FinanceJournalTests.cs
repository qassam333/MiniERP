using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Domain.Entities.Finance;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.Infrastructure;

namespace MiniERP.IntegrationTests.Web;

public sealed class FinanceJournalTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private static readonly Regex TokenRegex = new("__RequestVerificationToken[^>]*value=\"(?<token>[^\"]+)\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly MiniErpWebApplicationFactory _factory;
    public FinanceJournalTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Admin_CanPostBalancedJournal_AndLedgerTrialBalanceUpdates()
    {
        await _factory.SeedAsync(async sp =>
        {
            await FoundationTestData.EnsureSeededAsync(sp);
            var db = sp.GetRequiredService<MiniErpDbContext>();
            var company = await db.Companies.SingleAsync(x => x.DataAreaId == FoundationTestData.MainCompanyCode);
            if (!await db.MainAccounts.AnyAsync(x => x.CompanyId == company.RecId))
            {
                db.MainAccounts.AddRange(
                    new MainAccount(company.RecId, company.DataAreaId, "1000", "Cash / Bank", MainAccountType.Asset, true),
                    new MainAccount(company.RecId, company.DataAreaId, "3000", "Owner Equity", MainAccountType.Equity, true));
                await db.SaveChangesAsync();
            }
            if (!await db.NumberSequences.AnyAsync(x => x.CompanyId == company.RecId && x.SequenceCode == "JV"))
            {
                db.NumberSequences.Add(new MiniERP.Domain.Entities.System.NumberSequence(company.RecId, company.DataAreaId, "JV", "JV-", 1, 6));
                await db.SaveChangesAsync();
            }
        });

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client);

        var accounts = await GetAccountIdsAsync();
        var cash = accounts["1000"];
        var equity = accounts["3000"];

        var create = await client.GetAsync("/GeneralJournals/Create");
        var (createToken, _) = await ExtractAntiForgeryAsync(await create.Content.ReadAsStringAsync());
        var createRes = await client.PostAsync("/GeneralJournals/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = createToken,
            ["JournalDate"] = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["Description"] = "Owner capital injection",
            ["Lines[0].MainAccountId"] = cash.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Lines[0].DebitAmount"] = "1000.00",
            ["Lines[0].CreditAmount"] = "0",
            ["Lines[0].Description"] = "Cash in",
            ["Lines[1].MainAccountId"] = equity.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Lines[1].DebitAmount"] = "0",
            ["Lines[1].CreditAmount"] = "1000.00",
            ["Lines[1].Description"] = "Capital"
        }));
        Assert.Equal(HttpStatusCode.Redirect, createRes.StatusCode);
        var location = createRes.Headers.Location?.ToString();
        Assert.Contains("/GeneralJournals/Details/", location);
        var journalId = long.Parse(location!.Split('/').Last(), System.Globalization.CultureInfo.InvariantCulture);

        var details = await client.GetAsync(location);
        var (postToken, _) = await ExtractAntiForgeryAsync(await details.Content.ReadAsStringAsync());
        var postRes = await client.PostAsync($"/GeneralJournals/Post/{journalId}", new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = postToken }));
        Assert.Equal(HttpStatusCode.Redirect, postRes.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
        var usmfId = (await verifyDb.Companies.SingleAsync(x => x.DataAreaId == FoundationTestData.MainCompanyCode)).RecId;
        var journal = await verifyDb.GeneralJournals.Include(x => x.Lines).SingleAsync(x => x.RecId == journalId);
        Assert.Equal(JournalStatus.Posted, journal.Status);
        Assert.Equal(2, journal.Lines.Count);

        var entries = await verifyDb.LedgerEntries.Where(x => x.CompanyId == usmfId && x.SourceNumber == journal.JournalNumber).ToListAsync();
        Assert.Equal(2, entries.Count);
        Assert.Equal(1000m, entries.Sum(x => x.DebitAmount));
        Assert.Equal(1000m, entries.Sum(x => x.CreditAmount));
    }

    private async Task<Dictionary<string, long>> GetAccountIdsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
        var usmfId = (await db.Companies.SingleAsync(x => x.DataAreaId == FoundationTestData.MainCompanyCode)).RecId;
        return await db.MainAccounts.Where(x => x.CompanyId == usmfId).ToDictionaryAsync(x => x.AccountNumber, x => x.RecId);
    }

    private async Task SignInAndSelectCompanyAsync(HttpClient client)
    {
        var loginPage = await client.GetAsync("/Account/Login");
        var loginToken = ExtractToken(await loginPage.Content.ReadAsStringAsync());
        var loginResponse = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = loginToken,
            ["Email"] = FoundationTestData.AdminEmail,
            ["Password"] = FoundationTestData.AdminPassword,
            ["RememberMe"] = "false"
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        long companyId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            companyId = await db.Companies.Where(c => c.DataAreaId == FoundationTestData.MainCompanyCode).Select(c => c.RecId).SingleAsync();
        }

        var selectPage = await client.GetAsync("/Company/Select");
        var selectToken = ExtractToken(await selectPage.Content.ReadAsStringAsync());
        var selectResponse = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SelectedCompanyId"] = companyId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["__RequestVerificationToken"] = selectToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, selectResponse.StatusCode);
    }

    private static string ExtractToken(string html)
    {
        var m = TokenRegex.Match(html);
        Assert.True(m.Success, "Anti-forgery token not found.");
        return m.Groups["token"].Value;
    }

    private static Task<(string Token, long CompanyId)> ExtractAntiForgeryAsync(string html) => Task.FromResult((ExtractToken(html), 0L));
}
