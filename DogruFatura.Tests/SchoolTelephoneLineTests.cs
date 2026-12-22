using DogruFatura.Core.Models;
using DogruFatura.Core.Services;

namespace DogruFatura.Tests;

public sealed class SchoolTelephoneLineTests
{
    [Fact]
    public void ExistingSchoolKeepsItsLineAndCanStoreAnotherLine()
    {
        var directory = Directory.CreateTempSubdirectory("DogruFatura-telephone-");
        try
        {
            var path = Path.Combine(directory.FullName, "Okullar.json");
            File.WriteAllText(path, """
                {"SchemaVersion":1,"DataType":"schools","Data":[
                    {"InstitutionType":"İlkokul","Name":"Örnek İlkokulu","Vkn":"1000000001",
                     "ElectricityServiceNumber":"","TelephoneServiceNumber":"0020001",
                     "InternetServiceNumber":"","WaterServiceNumber":""}
                ]}
                """);
            var store = new SchoolDataStore(path);
            var school = Assert.Single(store.LoadOrCreate().Schools);
            Assert.Equal("0020001", Assert.Single(school.GetServiceNumbers("Telefon")));

            var updated = SchoolValidationService.Normalize(school with { SecondTelephoneServiceNumber = " 0010021 " });
            store.Save([updated]);
            DataDirectoryValidationService.ValidateFile(path);
            var reloaded = Assert.Single(new SchoolDataStore(path).LoadOrCreate().Schools);
            Assert.Equal(school.SchoolId, reloaded.SchoolId);
            Assert.Equal("0020001", reloaded.TelephoneServiceNumber);
            Assert.Equal("0010021", reloaded.SecondTelephoneServiceNumber);
            Assert.Equal(reloaded, InstitutionResolutionService.Resolve("", "Telefon", "0010021", Guid.Empty, [reloaded]));
            Assert.False(SchoolValidationService.Validate(reloaded with { SecondTelephoneServiceNumber = "0020001" }, []).IsValid);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void ClipboardImportDoesNotGuessTheLineForASchoolWithTwoPhones()
    {
        var school = new SchoolRecord("İlkokul", "Örnek İlkokulu", "1000000001", "", "0020001", "", "");
        const string row = "Örnek İlkokulu\tTelefon\tTEL-1\t2026-01-01\t2026-01-15\t1200\t200";
        var automatic = InvoicePasteService.Preview(row, [school], []);
        Assert.True(automatic.CanImport);
        var invoice = Assert.IsType<InvoiceRecord>(Assert.Single(automatic.Rows).Invoice);
        Assert.Equal("0020001", invoice.ServiceNumber);
        Assert.Equal(9.48m, invoice.StampDuty);
        Assert.Equal(1190.52m, invoice.PaymentAmount);

        var ambiguous = InvoicePasteService.Preview(row, [school with { SecondTelephoneServiceNumber = "0010021" }], []);
        Assert.False(ambiguous.CanImport);
        Assert.Contains("iki telefon hattı", Assert.Single(ambiguous.Rows).Message, StringComparison.Ordinal);
    }
}
