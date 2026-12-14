using PSPad.App.State.Investments;
using PSPad.Module.Investments.Accounts;
using PSPad.Module.Investments.Import;
using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Investments;

[UnitTest]
public class ImportFileListTests
{
    readonly ImportFileList _list = new();

    [Fact]
    public void TakesTenFilesAndRefusesTheEleventh()
    {
        for (var index = 0; index < ImportFileList.MaxFiles; index++)
        {
            Assert.True(_list.Add(ImportFiles.Read($"1000000{index}", ImportFiles.Deposit(4, index + 1))));
        }

        Assert.False(_list.Add(ImportFiles.Read("20000000", ImportFiles.Deposit(4, 99))));
        Assert.Equal(10, _list.Files.Count);
    }

    [Fact]
    public void PickingAgainAddsToTheListInOrder()
    {
        var first = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        var second = ImportFiles.Read("22222222", ImportFiles.Deposit(4, 2));

        _list.Add(first);
        _list.Add(second);

        Assert.Equal([first, second], _list.Files);
        Assert.Equal([first, second], _list.Importing);
    }

    [Fact]
    public void ASecondFileForTheSameAccountIsADuplicateAndIsSkipped()
    {
        var first = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        var second = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 2));
        _list.Add(first);
        _list.Add(second);

        Assert.False(_list.IsDuplicate(first));
        Assert.True(_list.IsDuplicate(second));
        Assert.True(_list.IsSkipped(second));
        Assert.Equal([first], _list.Importing);
        Assert.Equal(1, _list.Ticked);
    }

    [Fact]
    public void RemovingTheFirstOfTwoFilesForOneAccountLetsTheSecondImport()
    {
        var first = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        var second = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 2));
        _list.Add(first);
        _list.Add(second);

        _list.Remove(first);

        Assert.False(_list.IsDuplicate(second));
        Assert.Equal([second], _list.Importing);
    }

    [Fact]
    public void AnUnreadableFileIsSkippedAndDoesNotBlockTheOthers()
    {
        var broken = ImportFiles.Unreadable();
        var good = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        _list.Add(broken);
        _list.Add(good);

        Assert.True(_list.IsSkipped(broken));
        Assert.False(_list.IsDuplicate(broken));
        Assert.Equal([good], _list.Importing);
        Assert.True(_list.CanImport);
    }

    [Fact]
    public void AFileWhosePreviewHasAFileErrorIsSkipped()
    {
        var euro = new InvestmentAccount();
        euro.ApplyAll(InvestmentAccount.Decide(null, new CreateInvestmentAccount(Guid.NewGuid(), Given.User, Guid.NewGuid(), "IKE", "EUR",
            Broker.Xtb, "11111111"), DateTimeOffset.UnixEpoch));
        var mismatched = ImportFiles.Previewed(
            new ImportFileState("PLN_11111111.xlsx", ImportFiles.File("11111111", ImportFiles.Deposit(4, 1)).NamedAfter("PLN_11111111.xlsx"), null),
            [euro]);
        var good = ImportFiles.Read("22222222", ImportFiles.Deposit(4, 2));
        _list.Add(mismatched);
        _list.Add(good);

        Assert.NotNull(mismatched.Preview!.FileError);
        Assert.True(_list.IsSkipped(mismatched));
        Assert.Equal([good], _list.Importing);
        Assert.True(_list.CanImport);
    }

    [Fact]
    public void TheTickedCountAddsUpEveryImportingFile()
    {
        _list.Add(ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1), ImportFiles.Deposit(5, 2)));
        _list.Add(ImportFiles.Read("22222222", ImportFiles.Deposit(4, 3)));
        _list.Add(ImportFiles.Unreadable());

        Assert.Equal(3, _list.Ticked);
        Assert.True(_list.CreatesAccounts);
    }

    [Fact]
    public void NothingTickedOrNoFilesMeansNothingToImport()
    {
        Assert.False(_list.CanImport);

        var file = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        file.Toggle(file.Preview!.Rows[0]);
        ImportFiles.Previewed(file);
        _list.Add(file);

        Assert.Empty(_list.Importing);
        Assert.False(_list.CanImport);
    }

    [Fact]
    public void AFileStillFetchingRatesOrWithABlankNameHoldsTheImportBack()
    {
        var waiting = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        var unnamed = ImportFiles.Read("22222222", ImportFiles.Deposit(4, 2));
        _list.Add(waiting);
        _list.Add(unnamed);

        waiting.Fetching = true;
        Assert.False(_list.CanImport);

        waiting.Fetching = false;
        unnamed.Names["22222222"] = "";
        Assert.False(_list.CanImport);

        unnamed.Names["22222222"] = "Second";
        Assert.True(_list.CanImport);
    }

    [Fact]
    public void AFileWaitingForARateHoldsTheImportBack()
    {
        var dollars = ImportFiles.Previewed(new ImportFileState("USD_11111111.xlsx",
            ImportFiles.File("11111111", ImportFiles.Deposit(4, 1)).NamedAfter("USD_11111111.xlsx"), null));
        _list.Add(dollars);
        _list.Add(ImportFiles.Read("22222222", ImportFiles.Deposit(4, 2)));

        Assert.Equal(ImportRowStatus.WaitingForRate, dollars.Preview!.Rows[0].Status);
        Assert.False(_list.CanImport);
    }

    [Fact]
    public void TheCommandsImportEachFileInTurnWithTheNamesTypedForItsNewAccount()
    {
        var first = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        var second = ImportFiles.Read("22222222", ImportFiles.Deposit(4, 2), ImportFiles.Deposit(5, 3));
        second.Names["22222222"] = " Second ";
        _list.Add(first);
        _list.Add(second);

        var commands = _list.Commands(Given.User, Guid.NewGuid);

        var creates = commands.OfType<CreateInvestmentAccount>().ToList();
        Assert.Equal(["IKE 11111111", "Second"], creates.Select(create => create.Name));
        var records = commands.OfType<RecordInvestmentOperation>().ToList();
        Assert.Equal(3, records.Count);
        Assert.Equal(creates[0].AccountId, records[0].AccountId);
        Assert.All(records.Skip(1), record => Assert.Equal(creates[1].AccountId, record.AccountId));
        Assert.True(commands.ToList().IndexOf(creates[1]) > commands.ToList().IndexOf(records[0]));
    }

    [Fact]
    public void ANewAccountThatTwoFilesFeedIsCreatedOnceAndTakesBothFilesRows()
    {
        const string plans = "33333333";
        var trades = ImportFiles.Previewed(new ImportFileState("trades.xlsx", ImportFiles.File("11111111",
            ImportFiles.Deposit(4, 1), ImportFiles.Deposit(5, 2, "Investment Plans")) with
        {
            ProductNumbers = new Dictionary<string, string> { ["Investment Plans"] = plans },
        }, null));
        var plansFile = ImportFiles.Read(plans, ImportFiles.Deposit(4, 3));
        _list.Add(trades);
        _list.Add(plansFile);

        var commands = _list.Commands(Given.User, Guid.NewGuid);

        var creates = commands.OfType<CreateInvestmentAccount>().ToList();
        Assert.Equal(2, creates.Count);
        var plansAccount = Assert.Single(creates, create => create.BrokerAccountNumber == plans).AccountId;
        Assert.Equal(2, commands.OfType<RecordInvestmentOperation>().Count(record => record.AccountId == plansAccount));
    }

    [Fact]
    public void ANewTickerTwoFilesBuyIsEnsuredByEachFileWhichIsHarmless()
    {
        _list.Add(ImportFiles.Read("11111111", ImportFiles.Purchase(4, 1, "ACM.PL")));
        _list.Add(ImportFiles.Read("22222222", ImportFiles.Purchase(4, 2, "ACM.PL")));

        var commands = _list.Commands(Given.User, Guid.NewGuid);

        Assert.All(commands.OfType<EnsureInstrument>(), ensure => Assert.Equal("ACM.PL", ensure.Ticker));
        Assert.Equal(2, commands.OfType<RecordInvestmentOperation>().Count());
    }

    [Fact]
    public void OneFileLandsOnItsAccountAndSeveralLandOnInvestments()
    {
        var first = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        _list.Add(first);
        var commands = _list.Commands(Given.User, Guid.NewGuid);

        Assert.Equal($"/investments/{commands.OfType<CreateInvestmentAccount>().Single().AccountId}", _list.LandingHref);

        _list.Add(ImportFiles.Read("22222222", ImportFiles.Deposit(4, 2)));

        Assert.Equal("/investments", _list.LandingHref);
    }

    [Fact]
    public void ClearingEmptiesTheList()
    {
        _list.Add(ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1)));

        _list.Clear();

        Assert.Empty(_list.Files);
    }

    [Fact]
    public void TwoFilesThatEachFitButTogetherPassTheAccountCapHoldTheImportBack()
    {
        _list.ExistingAccounts = 31;
        var first = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        var second = ImportFiles.Read("22222222", ImportFiles.Deposit(4, 2));
        _list.Add(first);
        _list.Add(second);

        Assert.Null(first.Preview!.LimitError);
        Assert.Null(second.Preview!.LimitError);
        Assert.Equal(InvestmentImportPreviewer.AccountLimit, _list.LimitError);
        Assert.False(_list.CanImport);
    }

    [Fact]
    public void AccountsAtTheCapAcrossFilesStillImport()
    {
        _list.ExistingAccounts = 30;
        _list.Add(ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1)));
        _list.Add(ImportFiles.Read("22222222", ImportFiles.Deposit(4, 2)));

        Assert.Null(_list.LimitError);
        Assert.True(_list.CanImport);
    }

    [Fact]
    public void TwoFilesThatEachFitButTogetherPassTheInstrumentCapHoldTheImportBack()
    {
        _list.ExistingInstruments = 499;
        var first = ImportFiles.Read("11111111", ImportFiles.Purchase(4, 1, "AAA.PL"));
        var second = ImportFiles.Read("22222222", ImportFiles.Purchase(4, 2, "BBB.PL"));
        _list.Add(first);
        _list.Add(second);

        Assert.Null(first.Preview!.LimitError);
        Assert.Null(second.Preview!.LimitError);
        Assert.Equal("This import needs 1 more instruments than you can have.", _list.LimitError);
        Assert.False(_list.CanImport);
    }

    [Fact]
    public void ATickerSharedByTwoFilesCountsOnce()
    {
        _list.ExistingInstruments = 499;
        _list.Add(ImportFiles.Read("11111111", ImportFiles.Purchase(4, 1, "AAA.PL")));
        _list.Add(ImportFiles.Read("22222222", ImportFiles.Purchase(4, 2, "AAA.PL")));

        Assert.Null(_list.LimitError);
        Assert.True(_list.CanImport);
    }
}
