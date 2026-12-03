using System.Text;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Infrastructure;

/// <summary>Reading the answers of aaPanel, with bodies in the shapes its source writes.</summary>
public sealed class AaPanelReplyReaderTests
{
    /// <summary>A website page reads ids written as numbers or text, the state, the PHP version and the note.</summary>
    [Fact]
    public void Sites_ReadsThePageOfGetData()
    {
        var reply = Parse(
            """
            {"where": "", "page": "<div></div>", "data": [
              {"id": 3, "name": "example.test", "path": "/www/wwwroot/example.test", "status": "1", "ps": "client-1",
               "addtime": "2026-11-01 10:00:00", "edate": "0000-00-00", "php_version": "8.2", "project_type": "PHP"},
              {"id": "4", "name": "static.test", "path": "/www/wwwroot/static.test", "status": "0", "ps": "",
               "php_version": "Static"}
            ], "search_history": []}
            """);

        var sites = AaPanelReplyReader.Sites("data/getData", reply);

        Assert.Equal(2, sites.Count);
        Assert.Equal(3, sites[0].Id);
        Assert.True(sites[0].Running);
        Assert.Equal("82", sites[0].PhpVersion);
        Assert.Equal("client-1", sites[0].Note);
        Assert.Equal(4, sites[1].Id);
        Assert.False(sites[1].Running);
        Assert.Equal("00", sites[1].PhpVersion);
    }

    /// <summary>An FTP page reads the id, the website and the name, and leaves the clear text password unread.</summary>
    [Fact]
    public void FtpUsers_ReadsThePageAndNotThePassword()
    {
        var reply = Parse(
            """
            {"data": [{"id": 9, "pid": 3, "name": "acme01", "password": "Clear-text-1234", "status": "1",
                       "ps": "example.test", "addtime": "2026-11-01 10:00:00", "path": "/www/wwwroot/example.test"}]}
            """);

        var user = Assert.Single(AaPanelReplyReader.FtpUsers("data/getData", reply));

        Assert.Equal(9, user.Id);
        Assert.Equal(3, user.SiteId);
        Assert.Equal("acme01", user.Name);
        Assert.DoesNotContain("Clear-text-1234", user.ToString(), StringComparison.Ordinal);
    }

    /// <summary>The PHP versions are the codes of <c>GetPHPVersion</c>, each once.</summary>
    [Fact]
    public void PhpVersions_ReadsTheCodes()
    {
        var reply = Parse(
            """[{"version": "00", "name": "Static"}, {"version": "74", "name": "PHP-74"}, {"version": "other", "name": "Customize"}]""");

        Assert.Equal(new[] { "00", "74" }, AaPanelReplyReader.PhpVersions("site/GetPHPVersion", reply));
    }

    /// <summary>A creation answers the website's id and whether its FTP user was made.</summary>
    [Fact]
    public void CreatedSite_ReadsTheAddSiteAnswer()
    {
        var reply = Parse(
            """
            {"siteStatus": true, "siteId": 68, "ftpStatus": false, "databaseStatus": false, "ssl": false, "redirect": true}
            """);

        var created = AaPanelReplyReader.CreatedSite("site/AddSite", reply)!;

        Assert.Equal(68, created.SiteId);
        Assert.False(created.FtpCreated);
    }

    /// <summary>A plain refusal is no creation.</summary>
    [Fact]
    public void CreatedSite_PlainRefusal_IsNull()
    {
        var reply = Parse("""{"status": false, "msg": "The site you tried to add already exists!"}""");

        Assert.Null(AaPanelReplyReader.CreatedSite("site/AddSite", reply));
        var plain = AaPanelReplyReader.Plain(reply)!.Value;
        Assert.False(plain.Done);
        Assert.Equal("The site you tried to add already exists!", plain.Message);
    }

    /// <summary>A body that is not JSON, or a page without its rows, is a malformed answer.</summary>
    [Fact]
    public void MalformedBodies_AreMalformedAnswers()
    {
        var notJson = Assert.Throws<AaPanelApiException>(
            () => AaPanelReplyReader.Parse("data/getData", 200, Encoding.UTF8.GetBytes("<html></html>")));
        var noRows = Assert.Throws<AaPanelApiException>(
            () => AaPanelReplyReader.Sites("data/getData", Parse("""{"status": true}""")));

        Assert.Equal(AaPanelFailureKind.MalformedAnswer, notJson.Kind);
        Assert.Equal(AaPanelFailureKind.MalformedAnswer, noRows.Kind);
    }

    /// <summary>The version of <c>GetSystemTotal</c> is read and trimmed.</summary>
    [Fact]
    public void Version_ReadsGetSystemTotal()
    {
        var reply = Parse("""{"system": "Ubuntu 22.04", "version": "7.0.21", "memTotal": 1987}""");

        Assert.Equal("7.0.21", AaPanelReplyReader.Version(reply));
    }

    /// <summary>Parses a body as the channel does.</summary>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    private static Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Dtos.AaPanelReply Parse(string body)
    {
        return AaPanelReplyReader.Parse("test", 200, Encoding.UTF8.GetBytes(body));
    }
}
