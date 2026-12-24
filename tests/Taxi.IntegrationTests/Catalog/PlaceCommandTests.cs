using System.Text;
using Taxi.Host;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-11-n: the three commands of the places, and the file of <c>add-places</c>.</summary>
public sealed class PlaceCommandTests(TestDatabase database) : IClassFixture<TestDatabase>, IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("taxi-tests-").FullName;

    [Fact]
    public async Task The_commands_add_list_and_remove_places()
    {
        await using (var host = new TaxiHost(database.Connection))
        {
            await host.MigrateAsync();
        }

        var file = Path.Combine(_folder, "places.csv");
        // As a spreadsheet writes it: with the mark at its start, and with the ends of lines of Windows.
        await File.WriteAllTextAsync(
            file,
            "مكتب الشركة,Company office,33.513807,36.276528\r\n\"كراج \"\"البولمان\"\", حرستا\",,٣٣.٥٥٦,36.365\r\n,,,\r\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
            TestContext.Current.CancellationToken);

        Assert.Equal((0, "New places: 2. There already: 0.", ""), await RunAsync("add-places", file));
        Assert.Equal((0, "New places: 0. There already: 2.", ""), await RunAsync("add-places", file));

        // One wrong line: the right ones are not added either.
        await File.WriteAllTextAsync(file, "دوار,,33.5,36.3\nدوار آخر,,33.5\n", TestContext.Current.CancellationToken);
        var (exitCode, output, errors) = await RunAsync("add-places", file);
        Assert.Equal((1, ""), (exitCode, output));
        Assert.Contains("Nothing was added", errors, StringComparison.Ordinal);
        Assert.Contains("line 2: ", errors, StringComparison.Ordinal);

        var list = await RunAsync("list-places");
        Assert.Equal((0, ""), (list.ExitCode, list.Errors));
        var lines = list.Output.Split('\n', StringSplitOptions.TrimEntries);
        Assert.Equal(3, lines.Length);
        Assert.EndsWith("\t33.556 36.365\tكراج \"البولمان\", حرستا", lines[0], StringComparison.Ordinal);
        Assert.EndsWith("\t33.513807 36.276528\tمكتب الشركة\tCompany office", lines[1], StringComparison.Ordinal);
        Assert.Equal("Places: 2", lines[2]);

        var id = lines[0].Split('\t')[0];
        Assert.Equal((0, $"The place {id} is removed.", ""), await RunAsync("remove-place", id));
        Assert.Equal((1, "", "Not found."), await RunAsync("remove-place", id));
        Assert.Equal(["مكتب الشركة"], await database.QueryAsync<string>("SELECT name_arabic FROM catalog.places"));
    }

    [Fact]
    public async Task A_command_without_what_it_needs_says_how_it_is_used()
    {
        var answers = await Task.WhenAll(
            RunAsync("add-places"), RunAsync("add-places", Path.Combine(_folder, "nothing.csv")), RunAsync("remove-place", "مكتب"), RunAsync("remove-places"));

        Assert.All(
            answers.Zip([(1, "Usage: add-places <file>"), (1, "cannot be read"), (1, "Usage: remove-place <identifier>"), (2, "add-places, list-places, remove-place")]),
            pair =>
            {
                Assert.Equal(pair.Second.Item1, pair.First.ExitCode);
                Assert.Contains(pair.Second.Item2, pair.First.Errors, StringComparison.Ordinal);
            });
    }

    [Theory]
    [InlineData("مكتب,Office,33.5,36.3")]
    [InlineData("\uFEFFمكتب;Office;33.5;36.3")]
    [InlineData("مكتب\tOffice\t33.5\t36.3\r\n")]
    [InlineData("\r\n\"مكتب\",\"Office\",\"33.5\",\"36.3\"\r\n;;;")]
    [InlineData("مكتب, Office , +٣٣.٥ ,۳۶.3\n\n")]
    public void A_file_of_a_spreadsheet_is_read(string text)
    {
        var file = Read(text.Replace(";;;", ",,,", StringComparison.Ordinal));

        Assert.Empty(file.Problems);
        var place = Assert.Single(file.Places);
        Assert.Equal(("مكتب", "Office", new(33.5, 36.3)), (place.NameArabic, place.NameEnglish!.Trim(), place.Point));
    }

    [Fact]
    public void A_name_can_have_the_signs_of_another_file_in_it()
    {
        Assert.Equal("فرع أول, ثان", Read("فرع أول, ثان;;33.5;36.3").Places[0].NameArabic);
        Assert.Equal("فرع; أول", Read("\"فرع; أول\",,33.5,36.3").Places[0].NameArabic);
    }

    [Theory]
    [InlineData("", "There is no place in it.")]
    [InlineData("مكتب,Office,33.5\nمكتب,Office,33.5,36.3", "line 1: It needs 4 values")]
    [InlineData("مكتب,Office,33.5,36.3\nمكتب,Office,33.5,36.3,1", "line 2: It needs 4 values")]
    [InlineData("مكتب,Office,33.5,36.3\n\n\"مكتب,Office,33.5,36.3", "line 3: It needs 4 values")]
    [InlineData("مكتب,Office,north,36.3", "line 1: The latitude must be a number")]
    [InlineData("مكتب,Office,33.5,180.1", "line 1: The latitude must be a number")]
    [InlineData("مكتب,Office,33.5,1e1", "line 1: The latitude must be a number")]
    [InlineData("مكتب,Office,NaN,36.3", "line 1: The latitude must be a number")]
    [InlineData(" ,Office,33.5,36.3", "line 1, nameArabic: This field is required.")]
    public void A_wrong_line_is_named(string text, string problem)
    {
        Assert.StartsWith(problem, Assert.Single(Read(text).Problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_wrong_line_is_named_and_another_code_of_letters_is_refused()
    {
        Assert.Equal(3, Read($"a,,1\nb,,1,2\n{new string('c', 101)},{new string('d', 101)},1,2").Problems.Count);
        Assert.StartsWith("The file is not in UTF-8", Assert.Single(PlaceFile.Read([0xE3, 0xDF, 0x2C, 0x2C, 0x31]).Problems), StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static PlaceFile Read(string text) => PlaceFile.Read(Encoding.UTF8.GetBytes(text));

    /// <summary>In Production, because every environment allows these commands.</summary>
    private async Task<(int ExitCode, string Output, string Errors)> RunAsync(params string[] words)
    {
        var (exitCode, output, errors) = await HostProcess.RunAsync(
            [.. words, "--environment", "Production", "--ConnectionStrings:Taxi=" + database.Connection]);
        return (exitCode, output.Trim(), errors.Trim());
    }
}
