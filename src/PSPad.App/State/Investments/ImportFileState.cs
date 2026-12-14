using PSPad.Module.Investments.Import;

namespace PSPad.App.State.Investments;

public sealed class ImportFileState(string name, XtbFile? file, string? fileError)
{
    public Guid Key { get; } = Guid.NewGuid();

    public string Name { get; } = name;

    public XtbFile? File { get; } = file;

    public string? FileError { get; } = fileError;

    public string? Currency { get; set; }

    public IReadOnlyDictionary<ImportRateKey, (decimal Rate, DateOnly RateDate)> Rates { get; set; } =
        new Dictionary<ImportRateKey, (decimal, DateOnly)>();

    public HashSet<int> Unticked { get; } = [];

    public HashSet<int> TickedDeleted { get; } = [];

    public Dictionary<string, string> Names { get; } = new(StringComparer.Ordinal);

    public InvestmentImportPreview? Preview { get; set; }

    public bool Fetching { get; set; }

    public int Version { get; set; }

    public bool ErrorsOnly { get; set; }

    public int Ticked => Preview?.Rows.Count(row => row.Ticked) ?? 0;

    public int Waiting => Preview?.Rows.Count(row => row.Status == ImportRowStatus.WaitingForRate) ?? 0;

    public bool NamesValid => Preview is null || Preview.NewAccounts.All(proposal => !string.IsNullOrWhiteSpace(NameOf(proposal)));

    public string NameOf(NewAccountProposal proposal) => Names.GetValueOrDefault(proposal.AccountNumber) ?? proposal.Name;

    public static ImportFileState Read(string name, byte[]? bytes, string tooLarge)
    {
        if (bytes is null)
        {
            return new ImportFileState(name, null, tooLarge);
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            return new ImportFileState(name, XtbParser.Parse(XlsxReader.Read(stream)).NamedAfter(name), null);
        }
        catch (XtbFileError error)
        {
            return new ImportFileState(name, null, error.Message);
        }
    }

    public void Toggle(ImportRowPreview row)
    {
        var set = row.Status == ImportRowStatus.DeletedEarlier ? TickedDeleted : Unticked;
        if (!set.Remove(row.Row.SheetRow))
        {
            set.Add(row.Row.SheetRow);
        }
    }
}
