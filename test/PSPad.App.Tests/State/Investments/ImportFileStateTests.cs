using PSPad.App.State.Investments;
using PSPad.Module.Investments.Import;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Investments;

[UnitTest]
public class ImportFileStateTests
{
    [Fact]
    public void AFileOverTheSizeLimitIsAFileErrorNamedAfterTheFile()
    {
        var file = ImportFileState.Read("big.xlsx", null, "The file is larger than 5 MB.");

        Assert.Equal("big.xlsx", file.Name);
        Assert.Null(file.File);
        Assert.Equal("The file is larger than 5 MB.", file.FileError);
    }

    [Fact]
    public void AFileThatIsNotAWorkbookIsAFileError()
    {
        var file = ImportFileState.Read("notes.xlsx", [1, 2, 3], "too large");

        Assert.Null(file.File);
        Assert.Equal("This file is not an Excel workbook.", file.FileError);
    }

    [Fact]
    public void TogglingAToImportRowUnticksItAndTogglingAgainTicksIt()
    {
        var file = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1), ImportFiles.Deposit(5, 2));
        var row = file.Preview!.Rows[0];

        file.Toggle(row);
        ImportFiles.Previewed(file);

        Assert.Equal(1, file.Ticked);
        Assert.False(file.Preview.Rows[0].Ticked);

        file.Toggle(file.Preview.Rows[0]);
        ImportFiles.Previewed(file);

        Assert.Equal(2, file.Ticked);
    }

    [Fact]
    public void ANewAccountKeepsItsProposedNameUntilTheUserTypesOneAndABlankNameIsNotValid()
    {
        var file = ImportFiles.Read("11111111", ImportFiles.Deposit(4, 1));
        var proposal = Assert.Single(file.Preview!.NewAccounts);

        Assert.Equal("IKE 11111111", file.NameOf(proposal));
        Assert.True(file.NamesValid);

        file.Names[proposal.AccountNumber] = "  ";

        Assert.False(file.NamesValid);
    }
}
