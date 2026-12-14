using PSPad.App.State.Investments;
using PSPad.Module.Investments.Accounts;
using PSPad.Module.Investments.Import;

namespace PSPad.App.Tests.State.Investments;

internal static class ImportFiles
{
    static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
    static readonly DateTimeOffset Start = new(2026, 9, 1, 10, 0, 0, TimeSpan.Zero);

    public static XtbRow Deposit(int sheetRow, long id, string product = "IKE") =>
        new(sheetRow, "IKE deposit", XtbRowKind.Deposit, null, null, Start.AddMinutes(sheetRow), 100m, id.ToString(),
            "IKE deposit", product, null, null, null, []);

    public static XtbRow Purchase(int sheetRow, long id, string ticker) =>
        new(sheetRow, "Stock purchase", XtbRowKind.Buy, "Acme SA", ticker, Start.AddMinutes(sheetRow), 50m, id.ToString(),
            $"OPEN BUY {ticker} 1 @ 50", "IKE", (id + 1000).ToString(), 1m, 50m, []);

    public static XtbFile File(string number, params XtbRow[] rows) => new(number, "IKE", rows, null);

    public static ImportFileState Read(string number, params XtbRow[] rows) => Previewed(new ImportFileState($"{number}.xlsx", File(number, rows), null));

    public static ImportFileState Unreadable(string name = "broken.xlsx") => new(name, null, "This file is not an Excel workbook.");

    public static ImportFileState Previewed(ImportFileState state, IReadOnlyList<InvestmentAccount>? accounts = null, string currency = "PLN")
    {
        state.Preview = InvestmentImportPreviewer.Preview(state.File!, null, accounts ?? [], [], [], null, currency, Warsaw,
            state.Rates, state.Unticked, state.TickedDeleted);
        return state;
    }
}
