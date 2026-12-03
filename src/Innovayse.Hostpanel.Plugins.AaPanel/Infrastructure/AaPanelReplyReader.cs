using System.Globalization;
using System.Text.Json;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure;

/// <summary>
/// Reads the JSON aaPanel answers, in the one place the shape of those answers is known. A plain answer is
/// <c>{"status": bool, "msg": text}</c>; a listing is <c>{"data": [rows], "page": html, ...}</c>; <c>GetPHPVersion</c>
/// answers a list; <c>AddSite</c> answers <c>{"siteStatus": true, "siteId": n, "ftpStatus": bool, ...}</c> on success
/// and a plain answer on refusal. The FTP rows also carry each user's password in clear text, which is never read.
/// </summary>
internal static class AaPanelReplyReader
{
    /// <summary>Parses one answer.</summary>
    /// <param name="action">The action that was called, for the failure message.</param>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <param name="body">The answer body.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="AaPanelApiException">The body is not JSON.</exception>
    public static AaPanelReply Parse(string action, int httpStatus, byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return new AaPanelReply(httpStatus, document.RootElement.Clone());
        }
        catch (JsonException)
        {
            throw Malformed(action, httpStatus, "the answer is not JSON");
        }
    }

    /// <summary>Reads a plain answer.</summary>
    /// <param name="reply">The answer.</param>
    /// <returns>
    /// The status and the sentence, or <see langword="null"/> when the answer is not an object with a boolean
    /// <c>status</c>.
    /// </returns>
    public static (bool Done, string? Message)? Plain(AaPanelReply reply)
    {
        if (reply.Root.ValueKind != JsonValueKind.Object
            || !reply.Root.TryGetProperty(AaPanelFields.Status, out var status)
            || status.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return null;
        }

        return (status.GetBoolean(), Text(reply.Root, AaPanelFields.Message));
    }

    /// <summary>Reads the panel's version from a <c>GetSystemTotal</c> answer.</summary>
    /// <param name="reply">The answer.</param>
    /// <returns>The version, or <see langword="null"/> when the answer holds none.</returns>
    public static string? Version(AaPanelReply reply)
    {
        if (reply.Root.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var version = Text(reply.Root, AaPanelFields.Version);
        return string.IsNullOrWhiteSpace(version) ? null : version.Trim();
    }

    /// <summary>Reads the websites of one <c>getData</c> page.</summary>
    /// <param name="action">The action that was called, for the failure message.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The websites of the page.</returns>
    /// <exception cref="AaPanelApiException">The answer is not a page of websites.</exception>
    public static IReadOnlyList<AaPanelSite> Sites(string action, AaPanelReply reply)
    {
        var sites = new List<AaPanelSite>();
        foreach (var row in Rows(action, reply))
        {
            var id = Number(row, AaPanelFields.Id);
            var name = Text(row, AaPanelFields.Name);
            if (id is null || string.IsNullOrEmpty(name))
            {
                throw Malformed(action, reply.HttpStatus, "a website of the page has no id or no name");
            }

            sites.Add(new AaPanelSite(
                id.Value,
                name,
                Text(row, AaPanelFields.Path),
                Scalar(row, AaPanelFields.SiteStatus) == AaPanelFields.Started,
                AaPanelPhpVersions.FromListing(Text(row, AaPanelFields.ListedPhpVersion)),
                Text(row, AaPanelFields.Note)));
        }

        return sites;
    }

    /// <summary>Reads the FTP users of one <c>getData</c> page, leaving their passwords unread.</summary>
    /// <param name="action">The action that was called, for the failure message.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The FTP users of the page.</returns>
    /// <exception cref="AaPanelApiException">The answer is not a page of FTP users.</exception>
    public static IReadOnlyList<AaPanelFtpUser> FtpUsers(string action, AaPanelReply reply)
    {
        var users = new List<AaPanelFtpUser>();
        foreach (var row in Rows(action, reply))
        {
            var id = Number(row, AaPanelFields.Id);
            var name = Text(row, AaPanelFields.Name);
            if (id is null || string.IsNullOrEmpty(name))
            {
                throw Malformed(action, reply.HttpStatus, "an FTP user of the page has no id or no name");
            }

            users.Add(new AaPanelFtpUser(id.Value, Number(row, AaPanelFields.SiteId) ?? 0, name));
        }

        return users;
    }

    /// <summary>Reads the PHP version codes of a <c>GetPHPVersion</c> answer.</summary>
    /// <param name="action">The action that was called, for the failure message.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The codes, in the panel's order, each once; entries that are not a version code are left out.</returns>
    /// <exception cref="AaPanelApiException">The answer is not a list.</exception>
    public static IReadOnlyList<string> PhpVersions(string action, AaPanelReply reply)
    {
        if (reply.Root.ValueKind != JsonValueKind.Array)
        {
            throw Malformed(action, reply.HttpStatus, "the answer is not a list of PHP versions");
        }

        var codes = new List<string>();
        foreach (var entry in reply.Root.EnumerateArray())
        {
            var code = entry.ValueKind == JsonValueKind.Object ? Text(entry, AaPanelFields.VersionCode) : null;
            if (AaPanelPhpVersions.IsCode(code) && !codes.Contains(code, StringComparer.Ordinal))
            {
                codes.Add(code);
            }
        }

        return codes;
    }

    /// <summary>Reads the answer of a website the panel created.</summary>
    /// <param name="action">The action that was called, for the failure message.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The new website, or <see langword="null"/> when the answer is not a creation.</returns>
    /// <exception cref="AaPanelApiException">The answer says the website was created but names no id.</exception>
    public static AaPanelCreatedSite? CreatedSite(string action, AaPanelReply reply)
    {
        if (reply.Root.ValueKind != JsonValueKind.Object
            || !reply.Root.TryGetProperty(AaPanelFields.SiteCreated, out var created)
            || created.ValueKind != JsonValueKind.True)
        {
            return null;
        }

        var id = Number(reply.Root, AaPanelFields.CreatedSiteId)
            ?? throw Malformed(action, reply.HttpStatus, "the panel created a website but did not say which");
        var ftp = reply.Root.TryGetProperty(AaPanelFields.FtpCreated, out var ftpStatus)
            && ftpStatus.ValueKind == JsonValueKind.True;
        return new AaPanelCreatedSite(id, ftp);
    }

    /// <summary>Builds the failure for an answer that is not what the action answers.</summary>
    /// <param name="action">The action.</param>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <param name="problem">What was wrong, with no panel text in it.</param>
    /// <returns>The exception to throw.</returns>
    public static AaPanelApiException Malformed(string action, int httpStatus, string problem)
    {
        return new AaPanelApiException(action, AaPanelFailureKind.MalformedAnswer, httpStatus, problem);
    }

    /// <summary>Reads the rows of a <c>getData</c> page.</summary>
    /// <param name="action">The action that was called, for the failure message.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The rows, each a JSON object.</returns>
    /// <exception cref="AaPanelApiException">The answer has no list of rows, or a row is not an object.</exception>
    private static IEnumerable<JsonElement> Rows(string action, AaPanelReply reply)
    {
        if (reply.Root.ValueKind != JsonValueKind.Object
            || !reply.Root.TryGetProperty(AaPanelFields.Data, out var data)
            || data.ValueKind != JsonValueKind.Array)
        {
            throw Malformed(action, reply.HttpStatus, "the answer is not a page of rows");
        }

        var rows = new List<JsonElement>();
        foreach (var row in data.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object)
            {
                throw Malformed(action, reply.HttpStatus, "a row of the page is not an object");
            }

            rows.Add(row);
        }

        return rows;
    }

    /// <summary>Reads a member that is a string.</summary>
    /// <param name="element">The object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The text, or <see langword="null"/> when the member is missing or not a string.</returns>
    private static string? Text(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    /// <summary>Reads a member that is a string or a number as text; aaPanel writes some numbers either way.</summary>
    /// <param name="element">The object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The text, or <see langword="null"/> when the member is missing or another kind.</returns>
    private static string? Scalar(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
    }

    /// <summary>Reads a member that is a whole number, written as a number or as a string of digits.</summary>
    /// <param name="element">The object.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The number, or <see langword="null"/> when the member is missing or not a whole number.</returns>
    private static long? Number(JsonElement element, string name)
    {
        var text = Scalar(element, name);
        return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
    }
}
