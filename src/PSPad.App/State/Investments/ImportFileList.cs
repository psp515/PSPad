using PSPad.Abstractions;
using PSPad.Module.Investments.Accounts;
using PSPad.Module.Investments.Import;
using PSPad.Module.Investments.Portfolio;

namespace PSPad.App.State.Investments;

public sealed class ImportFileList
{
    public const int MaxFiles = 10;

    readonly List<ImportFileState> _files = [];
    readonly Dictionary<string, Guid> _newAccountIds = new(StringComparer.Ordinal);

    public IReadOnlyList<ImportFileState> Files => _files;

    public int ExistingAccounts { get; set; }

    public int ExistingInstruments { get; set; }

    public string? LimitError
    {
        get
        {
            var newAccounts = Importing.SelectMany(file => file.Preview!.NewAccounts).Select(proposal => proposal.AccountNumber)
                .Distinct(StringComparer.Ordinal).Count();
            if (ExistingAccounts + newAccounts > InvestmentPortfolio.MaxAccounts)
            {
                return InvestmentImportPreviewer.AccountLimit;
            }

            var newTickers = Importing.SelectMany(file => file.Preview!.NewTickers).Distinct(StringComparer.Ordinal).Count();
            return InvestmentImportPreviewer.InstrumentLimitOf(ExistingInstruments, newTickers);
        }
    }

    public IReadOnlyList<ImportFileState> Importing => [.. _files.Where(file => !IsSkipped(file) && file.Ticked > 0)];

    public int Ticked => Importing.Sum(file => file.Ticked);

    public bool CreatesAccounts => Importing.Any(file => file.Preview!.NewAccounts.Any());

    public bool CanImport => Importing.Count > 0 && LimitError is null
        && !_files.Where(file => !IsSkipped(file)).Any(HoldsBack);

    public string LandingHref => Importing is [var only] ? $"/investments/{LandingAccountOf(only)}" : "/investments";

    public bool Add(ImportFileState file)
    {
        if (_files.Count >= MaxFiles)
        {
            return false;
        }

        _files.Add(file);
        return true;
    }

    public void Remove(ImportFileState file) => _files.Remove(file);

    public void Clear() => _files.Clear();

    public bool IsDuplicate(ImportFileState file) =>
        file.File is { } read
        && _files.TakeWhile(other => other != file).Any(other => other.File?.AccountNumber == read.AccountNumber);

    public bool IsSkipped(ImportFileState file) =>
        file.File is null || file.FileError is not null || IsDuplicate(file) || file.Preview?.FileError is not null;

    public IReadOnlyList<ICommand> Commands(Guid userId, Func<Guid> newId)
    {
        var created = new HashSet<Guid>();
        var commands = new List<ICommand>();

        foreach (var file in Importing)
        {
            var newAccounts = file.Preview!.NewAccounts.ToDictionary(proposal => proposal.AccountNumber,
                proposal => new NewAccountChoice(NewAccountIdOf(proposal.AccountNumber), file.NameOf(proposal).Trim()),
                StringComparer.Ordinal);
            commands.AddRange(InvestmentImportPlan.Commands(file.Preview, userId, newAccounts, file.Rates, newId)
                .Where(command => command is not CreateInvestmentAccount create || created.Add(create.AccountId)));
        }

        return commands;
    }

    static bool HoldsBack(ImportFileState file) =>
        file.Fetching || !file.NamesValid || file.Waiting > 0 || file.Preview is null || file.Preview.LimitError is not null
        || file.Ticked > 0 && !file.Preview.CanImport;

    Guid LandingAccountOf(ImportFileState file)
    {
        var landing = file.Preview!.Accounts.FirstOrDefault(section => section.Rows.Any(row => row.Ticked)) ?? file.Preview.Accounts[0];
        return landing.Account?.Id ?? NewAccountIdOf(landing.AccountNumber);
    }

    Guid NewAccountIdOf(string number)
    {
        if (!_newAccountIds.TryGetValue(number, out var id))
        {
            id = Guid.NewGuid();
            _newAccountIds[number] = id;
        }

        return id;
    }
}
