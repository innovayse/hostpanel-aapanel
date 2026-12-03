using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

/// <summary>
/// The fake aaPanel: an HTTP handler that keeps websites and FTP users in memory and answers the API actions the plugin
/// calls with the member names, shapes and sentences of aaPanel's source (<c>class/panelSite.py</c>,
/// <c>class/ftp.py</c>, <c>class/data.py</c>, <c>class/common.py</c>). Like the real panel it checks the signature of
/// every request before the action runs, answers a refusal with HTTP 200 and <c>{"status": false, "msg": ...}</c>,
/// keeps a website whose FTP user fails, echoes the FTP password in a creation's answer and lists FTP passwords in clear
/// text. Every request is recorded.
/// </summary>
internal sealed class FakeAaPanel : HttpMessageHandler
{
    /// <summary>The API key the fake accepts; synthetic.</summary>
    public const string ApiKey = "sample-api-key-7731-not-real";

    /// <summary>The version the fake reports.</summary>
    public const string PanelVersion = "7.0.21";

    /// <summary>The address the fake names when it refuses the caller's address; a documentation address.</summary>
    public const string CallerAddress = "203.0.113.5";

    /// <summary>The websites.</summary>
    private readonly List<FakeSite> _sites = [];

    /// <summary>The FTP users.</summary>
    private readonly List<FakeFtpUser> _ftpUsers = [];

    /// <summary>The next id of a website.</summary>
    private long _nextSiteId = 1;

    /// <summary>The next id of an FTP user.</summary>
    private long _nextFtpId = 1;

    /// <summary>Gets the PHP version codes installed on the fake server.</summary>
    public List<string> PhpVersions { get; } = ["00", "74", "82"];

    /// <summary>Gets every request received, in order.</summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>Gets the sentence an action is refused with, by action; the action then changes nothing.</summary>
    public Dictionary<string, string> RefuseWith { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the actions that apply and then never answer, the way a lost answer or a timeout looks to the caller.
    /// </summary>
    public HashSet<string> ApplyThenTimeOut { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets or sets a value indicating whether the caller's address is missing from the API allow list.</summary>
    public bool AddressNotAllowed { get; set; }

    /// <summary>Gets or sets a value indicating whether the API is switched off, so the panel redirects to its login.</summary>
    public bool ApiSwitchedOff { get; set; }

    /// <summary>Gets or sets a value indicating whether Pure-FTPd is not installed, so no FTP user can be made.</summary>
    public bool FtpServerMissing { get; set; }

    /// <summary>Gets or sets a status every request is answered with before it is looked at; <see langword="null"/> answers normally.</summary>
    public HttpStatusCode? ForcedStatus { get; set; }

    /// <summary>Gets or sets a body every request is answered with before it is looked at; <see langword="null"/> answers normally.</summary>
    public string? ForcedBody { get; set; }

    /// <summary>Gets or sets the address every answer claims to come from, or <see langword="null"/> for the request's own.</summary>
    public Uri? AnswerFromAddress { get; set; }

    /// <summary>Gets the websites.</summary>
    public IReadOnlyList<FakeSite> Sites => _sites;

    /// <summary>Gets the FTP users.</summary>
    public IReadOnlyList<FakeFtpUser> FtpUsers => _ftpUsers;

    /// <summary>Adds a website with an FTP user linked to it, the shape of an account the plugin made.</summary>
    /// <param name="username">The FTP user name.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="running">Whether the website is started.</param>
    /// <param name="phpVersion">The PHP version code.</param>
    /// <param name="note">The note.</param>
    /// <returns>The website.</returns>
    public FakeSite AddAccount(
        string username = ProviderHarness.SampleUsername,
        string domain = ProviderHarness.SampleDomain,
        bool running = true,
        string phpVersion = "82",
        string note = ProviderHarness.SampleClientReference)
    {
        var site = AddSite(domain, running, phpVersion, note);
        AddFtpUser(username, site.Id, "Existing-pass-1180");
        return site;
    }

    /// <summary>Adds a website without an FTP user.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="running">Whether the website is started.</param>
    /// <param name="phpVersion">The PHP version code.</param>
    /// <param name="note">The note.</param>
    /// <returns>The website.</returns>
    public FakeSite AddSite(string domain, bool running = true, string phpVersion = "82", string note = "")
    {
        var site = new FakeSite
        {
            Id = _nextSiteId++,
            Name = domain,
            Path = "/www/wwwroot/" + domain,
            Running = running,
            PhpVersion = phpVersion,
            Note = note,
        };
        _sites.Add(site);
        return site;
    }

    /// <summary>Adds an FTP user.</summary>
    /// <param name="username">The user name.</param>
    /// <param name="siteId">The website it belongs to, or 0.</param>
    /// <param name="password">The password.</param>
    /// <returns>The user.</returns>
    public FakeFtpUser AddFtpUser(string username, long siteId, string password)
    {
        var user = new FakeFtpUser { Id = _nextFtpId++, SiteId = siteId, Name = username, Password = password };
        _ftpUsers.Add(user);
        return user;
    }

    /// <summary>Finds a website by its domain.</summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The website, or <see langword="null"/>.</returns>
    public FakeSite? FindSite(string domain)
    {
        return _sites.FirstOrDefault(site => site.Name == domain);
    }

    /// <summary>Finds an FTP user by name.</summary>
    /// <param name="username">The user name.</param>
    /// <returns>The user, or <see langword="null"/>.</returns>
    public FakeFtpUser? FindFtpUser(string username)
    {
        return _ftpUsers.FirstOrDefault(user => user.Name == username);
    }

    /// <summary>Counts the requests of one action.</summary>
    /// <param name="action">The action.</param>
    /// <returns>How many were received.</returns>
    public int CountOf(string action)
    {
        return Requests.Count(request => request.Action == action);
    }

    /// <summary>Computes the signature the panel expects for a time, the way <c>get_sk</c> does.</summary>
    /// <param name="requestTime">The time field as sent.</param>
    /// <returns>The token.</returns>
    public static string ExpectedToken(string requestTime)
    {
        return Md5(requestTime + Md5(ApiKey));
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var fields = ParseForm(body);
        var address = request.RequestUri!;
        var query = ParseForm(address.Query.TrimStart('?'));
        var action = query.GetValueOrDefault("action", string.Empty);
        Requests.Add(new RecordedRequest(
            request.Method,
            address,
            address.AbsolutePath.Trim('/'),
            action,
            fields,
            request.Content?.Headers.ContentType?.MediaType));

        if (ForcedStatus is { } forced)
        {
            return Answer(request, forced, ForcedBody ?? string.Empty);
        }

        if (ForcedBody is { } text)
        {
            return Answer(request, HttpStatusCode.OK, text);
        }

        if (ApiSwitchedOff)
        {
            var redirect = Answer(request, HttpStatusCode.Found, string.Empty);
            redirect.Headers.Location = new Uri(address, "/login");
            return redirect;
        }

        var check = CheckRequest(fields);
        if (check is not null)
        {
            return Answer(request, HttpStatusCode.OK, check);
        }

        if (RefuseWith.TryGetValue(action, out var sentence))
        {
            return Answer(request, HttpStatusCode.OK, Plain(false, sentence));
        }

        var reply = Dispatch(address.AbsolutePath.Trim('/'), action, fields);
        if (ApplyThenTimeOut.Remove(action))
        {
            // HttpClient reports its own timeout as a cancellation with a TimeoutException inside.
            throw new TaskCanceledException("The request timed out.", new TimeoutException());
        }

        return Answer(request, HttpStatusCode.OK, reply);
    }

    /// <summary>Hashes a text as aaPanel's <c>public.md5</c> does.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Lower case hexadecimal MD5 of the UTF-8 bytes.</returns>
    private static string Md5(string text)
    {
        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    /// <summary>Reads a form encoded text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The fields, by name.</returns>
    private static Dictionary<string, string> ParseForm(string text)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in text.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            fields[Decode(parts[0])] = parts.Length > 1 ? Decode(parts[1]) : string.Empty;
        }

        return fields;
    }

    /// <summary>Decodes one form encoded part.</summary>
    /// <param name="part">The part.</param>
    /// <returns>The text.</returns>
    private static string Decode(string part)
    {
        return Uri.UnescapeDataString(part.Replace('+', ' '));
    }

    /// <summary>Writes a plain answer.</summary>
    /// <param name="status">Whether the action was carried out.</param>
    /// <param name="message">The sentence.</param>
    /// <returns>The JSON.</returns>
    private static string Plain(bool status, string message)
    {
        return JsonSerializer.Serialize(new Dictionary<string, object> { ["status"] = status, ["msg"] = message });
    }

    /// <summary>Writes a page of a table the way <c>getData</c> does.</summary>
    /// <param name="rows">The rows of the page.</param>
    /// <returns>The JSON.</returns>
    private static string Page(IEnumerable<Dictionary<string, object>> rows)
    {
        return JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["where"] = string.Empty,
            ["page"] = "<div><span class='Pcurrent'>1</span></div>",
            ["data"] = rows.ToList(),
            ["search_history"] = Array.Empty<string>(),
        });
    }

    /// <summary>Builds an answer.</summary>
    /// <param name="request">The request answered.</param>
    /// <param name="status">The status.</param>
    /// <param name="body">The body.</param>
    /// <returns>The response.</returns>
    private HttpResponseMessage Answer(HttpRequestMessage request, HttpStatusCode status, string body)
    {
        var answered = AnswerFromAddress is { } other ? new HttpRequestMessage(HttpMethod.Post, other) : request;
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
            RequestMessage = answered,
        };
    }

    /// <summary>Checks a request the way <c>get_sk</c> does before any action runs.</summary>
    /// <param name="fields">The form fields.</param>
    /// <returns>The refusal, or <see langword="null"/> when the request may run.</returns>
    private string? CheckRequest(IReadOnlyDictionary<string, string> fields)
    {
        if (AddressNotAllowed)
        {
            return Plain(false, "IP validation failed, your access IP is[" + CallerAddress + "]");
        }

        var time = fields.GetValueOrDefault("request_time");
        var token = fields.GetValueOrDefault("request_token");
        return time is not null && token == ExpectedToken(time)
            ? null
            : Plain(false, "Secret key verification failed");
    }

    /// <summary>Runs one action.</summary>
    /// <param name="route">The route.</param>
    /// <param name="action">The action.</param>
    /// <param name="fields">The form fields.</param>
    /// <returns>The JSON answer.</returns>
    private string Dispatch(string route, string action, IReadOnlyDictionary<string, string> fields)
    {
        return (route, action) switch
        {
            ("system", "GetSystemTotal") => JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["system"] = "Ubuntu 22.04.4 LTS x86_64(Py3.7.16)",
                ["version"] = PanelVersion,
                ["time"] = "3 days",
                ["cpuNum"] = 2,
                ["memTotal"] = 1987,
            }),
            ("data", "getData") => GetData(fields),
            ("site", "GetPHPVersion") => JsonSerializer.Serialize(PhpVersions.Select(code =>
                new Dictionary<string, string> { ["version"] = code, ["name"] = code == "00" ? "Static" : "PHP-" + code })),
            ("site", "AddSite") => AddSite(fields),
            ("site", "DeleteSite") => DeleteSite(fields),
            ("site", "SiteStop") => SetRunning(fields, false),
            ("site", "SiteStart") => SetRunning(fields, true),
            ("site", "SetPHPVersion") => SetPhpVersion(fields),
            ("ftp", "AddUser") => AddUserAction(fields),
            ("ftp", "SetUserPassword") => SetUserPassword(fields),
            _ => Plain(false, "Unknown action"),
        };
    }

    /// <summary>Answers <c>getData</c> for the <c>sites</c> and <c>ftps</c> tables, page by page, ordered by id.</summary>
    /// <param name="fields">The form fields.</param>
    /// <returns>The JSON answer.</returns>
    private string GetData(IReadOnlyDictionary<string, string> fields)
    {
        var page = int.Parse(fields.GetValueOrDefault("p", "1"), System.Globalization.CultureInfo.InvariantCulture);
        var limit = int.Parse(fields.GetValueOrDefault("limit", "20"), System.Globalization.CultureInfo.InvariantCulture);
        var search = fields.GetValueOrDefault("search", string.Empty);
        bool Matches(string name, string note)
        {
            return search.Length == 0
                || name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || note.Contains(search, StringComparison.OrdinalIgnoreCase);
        }

        if (fields.GetValueOrDefault("table") == "sites")
        {
            return Page(_sites.Where(site => Matches(site.Name, site.Note))
                .OrderBy(site => site.Id)
                .Skip((page - 1) * limit)
                .Take(limit)
                .Select(site => new Dictionary<string, object>
                {
                    ["id"] = site.Id,
                    ["name"] = site.Name,
                    ["path"] = site.Path,
                    ["status"] = site.Running ? "1" : "0",
                    ["ps"] = site.Note,
                    ["addtime"] = "2026-11-01 10:00:00",
                    ["edate"] = "0000-00-00",
                    ["backup_count"] = 0,
                    ["domain"] = 1,
                    ["ssl"] = -1,
                    ["php_version"] = site.PhpVersion == "00" ? "Static" : site.PhpVersion[0] + "." + site.PhpVersion[1..],
                    ["project_type"] = "PHP",
                }));
        }

        return Page(_ftpUsers.Where(user => Matches(user.Name, string.Empty))
            .OrderBy(user => user.Id)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(user => new Dictionary<string, object>
            {
                ["id"] = user.Id,
                ["pid"] = user.SiteId,
                ["name"] = user.Name,
                ["password"] = user.Password,
                ["status"] = "1",
                ["ps"] = string.Empty,
                ["addtime"] = "2026-11-01 10:00:00",
                ["path"] = "/www/wwwroot",
            }));
    }

    /// <summary>Answers <c>AddSite</c>: the website first, then the FTP user, whose failure keeps the website.</summary>
    /// <param name="fields">The form fields.</param>
    /// <returns>The JSON answer.</returns>
    private string AddSite(IReadOnlyDictionary<string, string> fields)
    {
        using var webName = JsonDocument.Parse(fields["webname"]);
        var domain = webName.RootElement.GetProperty("domain").GetString()!.ToLowerInvariant();
        if (!PhpVersions.Contains(fields.GetValueOrDefault("version", string.Empty)))
        {
            return Plain(false, "Requested PHP version does NOT exist!");
        }

        if (FindSite(domain) is not null)
        {
            return Plain(false, "The site you tried to add already exists!");
        }

        var site = AddSite(domain, true, fields["version"], fields.GetValueOrDefault("ps", string.Empty));
        var reply = new Dictionary<string, object>
        {
            ["siteStatus"] = true,
            ["siteId"] = site.Id,
            ["ftpStatus"] = false,
            ["databaseStatus"] = false,
            ["ssl"] = false,
            ["redirect"] = true,
        };
        if (fields.GetValueOrDefault("ftp") == "true" && AddUser(fields, site.Id) is null)
        {
            reply["ftpStatus"] = true;
            reply["ftpUser"] = fields["ftp_username"];
            reply["ftpPass"] = fields["ftp_password"];
        }

        return JsonSerializer.Serialize(reply);
    }

    /// <summary>Answers <c>AddUser</c>.</summary>
    /// <param name="fields">The form fields.</param>
    /// <returns>The JSON answer.</returns>
    private string AddUserAction(IReadOnlyDictionary<string, string> fields)
    {
        var siteId = long.Parse(fields.GetValueOrDefault("pid", "0"), System.Globalization.CultureInfo.InvariantCulture);
        return AddUser(fields, siteId) is { } refusal ? Plain(false, refusal) : Plain(true, "Setup successfully!");
    }

    /// <summary>Creates an FTP user with the checks of <c>ftp.AddUser</c>.</summary>
    /// <param name="fields">The form fields.</param>
    /// <param name="siteId">The website the user belongs to.</param>
    /// <returns>The refusal sentence, or <see langword="null"/> when the user was created.</returns>
    private string? AddUser(IReadOnlyDictionary<string, string> fields, long siteId)
    {
        var name = fields.GetValueOrDefault("ftp_username", string.Empty).Trim();
        var password = fields.GetValueOrDefault("ftp_password", string.Empty).Trim();
        if (FtpServerMissing)
        {
            return "Please install the Pure-FTPd service in the software store first.";
        }

        if (FindFtpUser(name) is not null)
        {
            return "User [" + name + "] exists!";
        }

        if (password.Length < 6)
        {
            return "Password must be at least [6] characters";
        }

        AddFtpUser(name, siteId, password);
        return null;
    }

    /// <summary>Answers <c>DeleteSite</c>, removing the FTP users of the website as <c>ftp=1</c> asks.</summary>
    /// <param name="fields">The form fields.</param>
    /// <returns>The JSON answer.</returns>
    private string DeleteSite(IReadOnlyDictionary<string, string> fields)
    {
        var id = long.Parse(fields["id"], System.Globalization.CultureInfo.InvariantCulture);
        var site = _sites.FirstOrDefault(candidate => candidate.Id == id);
        if (site is null)
        {
            return Plain(false, "Specified site does NOT exist");
        }

        _sites.Remove(site);
        if (fields.GetValueOrDefault("ftp") == "1")
        {
            _ftpUsers.RemoveAll(user => user.SiteId == id);
        }

        return Plain(true, "Successfully deleted site!");
    }

    /// <summary>Answers <c>SiteStart</c> and <c>SiteStop</c>; a stop of a stopped website answers success.</summary>
    /// <param name="fields">The form fields.</param>
    /// <param name="running">The wanted state.</param>
    /// <returns>The JSON answer.</returns>
    private string SetRunning(IReadOnlyDictionary<string, string> fields, bool running)
    {
        var id = long.Parse(fields["id"], System.Globalization.CultureInfo.InvariantCulture);
        var site = _sites.FirstOrDefault(candidate => candidate.Id == id && candidate.Name == fields["name"]);
        if (site is not null)
        {
            site.Running = running;
        }

        return Plain(true, running ? "Site started" : "Site stopped");
    }

    /// <summary>Answers <c>SetPHPVersion</c>, which like the real panel does not check that the version is installed.</summary>
    /// <param name="fields">The form fields.</param>
    /// <returns>The JSON answer.</returns>
    private string SetPhpVersion(IReadOnlyDictionary<string, string> fields)
    {
        var site = FindSite(fields["siteName"]);
        if (site is null)
        {
            return Plain(false, "Setup failed, no enable-php-xx related configuration items were found in the website configuration file!");
        }

        site.PhpVersion = fields["version"];
        return Plain(true, "Successfully changed PHP Version of site [" + site.Name + "] to PHP-" + site.PhpVersion);
    }

    /// <summary>Answers <c>SetUserPassword</c>.</summary>
    /// <param name="fields">The form fields.</param>
    /// <returns>The JSON answer.</returns>
    private string SetUserPassword(IReadOnlyDictionary<string, string> fields)
    {
        var id = long.Parse(fields["id"], System.Globalization.CultureInfo.InvariantCulture);
        var user = _ftpUsers.FirstOrDefault(candidate => candidate.Id == id && candidate.Name == fields["ftp_username"]);
        if (user is null)
        {
            return Plain(false, "Failed to delete");
        }

        var password = fields["new_password"].Trim();
        if (password.Length < 6)
        {
            return Plain(false, "Password must be at least [6] characters");
        }

        user.Password = password;
        return Plain(true, "Setup successfully!");
    }
}
