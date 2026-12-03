namespace Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;

/// <summary>
/// The names of the form fields the plugin sends and of the members aaPanel answers with, and the sentences of its
/// request check (<c>class/common.py</c>, <c>get_sk</c>), all as they are written in aaPanel's source.
/// </summary>
internal static class AaPanelFields
{
    /// <summary>The field that carries the time of the request, in Unix seconds.</summary>
    public const string RequestTime = "request_time";

    /// <summary>The field that carries the signature: MD5 of the time followed by the MD5 of the API key.</summary>
    public const string RequestToken = "request_token";

    /// <summary>The query member that names the action.</summary>
    public const string Action = "action";

    /// <summary>The member of a plain answer that says whether the action was carried out.</summary>
    public const string Status = "status";

    /// <summary>The member of a plain answer that holds the panel's sentence.</summary>
    public const string Message = "msg";

    /// <summary>The member of <c>GetSystemTotal</c> that holds the panel's version.</summary>
    public const string Version = "version";

    /// <summary>The member of a <c>getData</c> answer that holds the rows of the page.</summary>
    public const string Data = "data";

    /// <summary>The <c>getData</c> field that names the table.</summary>
    public const string Table = "table";

    /// <summary>The table of websites.</summary>
    public const string SitesTable = "sites";

    /// <summary>The table of FTP users.</summary>
    public const string FtpTable = "ftps";

    /// <summary>The <c>getData</c> field of the page number, counted from 1.</summary>
    public const string Page = "p";

    /// <summary>The <c>getData</c> field of the number of rows per page.</summary>
    public const string Limit = "limit";

    /// <summary>The <c>getData</c> field of the search text; the panel matches it anywhere in the name or the note.</summary>
    public const string Search = "search";

    /// <summary>The <c>getData</c> field of the website category; <c>-1</c> is every category.</summary>
    public const string Type = "type";

    /// <summary>The <c>getData</c> value of <see cref="Type"/> for every category.</summary>
    public const string AllTypes = "-1";

    /// <summary>The <c>getData</c> field of the order; ordered by id the pages never overlap.</summary>
    public const string Order = "order";

    /// <summary>The <c>getData</c> value of <see cref="Order"/> that lists the oldest row first.</summary>
    public const string ById = "id asc";

    /// <summary>The member of a row that holds its id.</summary>
    public const string Id = "id";

    /// <summary>The member of a row that holds its name.</summary>
    public const string Name = "name";

    /// <summary>The member of an FTP user row that holds the id of its website.</summary>
    public const string SiteId = "pid";

    /// <summary>The member of a website row that holds its note.</summary>
    public const string Note = "ps";

    /// <summary>The member of a website row that holds its state, <c>1</c> started and <c>0</c> stopped.</summary>
    public const string SiteStatus = "status";

    /// <summary>The value of <see cref="SiteStatus"/> of a started website.</summary>
    public const string Started = "1";

    /// <summary>The member of a website row that holds its PHP version, as <c>8.2</c> or <c>Static</c>.</summary>
    public const string ListedPhpVersion = "php_version";

    /// <summary>The member of a <c>GetPHPVersion</c> entry that holds the version code.</summary>
    public const string VersionCode = "version";

    /// <summary>The <c>AddSite</c> field that holds the domains, as JSON text.</summary>
    public const string WebName = "webname";

    /// <summary>The <c>AddSite</c> and <c>AddUser</c> field of the root folder.</summary>
    public const string Path = "path";

    /// <summary>The <c>AddSite</c> field of the website category; 0 is the default category.</summary>
    public const string TypeId = "type_id";

    /// <summary>The <c>AddSite</c> value of <see cref="TypeId"/>: the default category.</summary>
    public const string DefaultCategory = "0";

    /// <summary>The <c>AddSite</c> field of the project type.</summary>
    public const string ProjectType = "type";

    /// <summary>The <c>AddSite</c> value of <see cref="ProjectType"/> for a PHP website.</summary>
    public const string PhpProject = "PHP";

    /// <summary>The <c>AddSite</c> and <c>SetPHPVersion</c> field of the PHP version code.</summary>
    public const string PhpVersion = "version";

    /// <summary>The <c>AddSite</c> field of the port the website answers on.</summary>
    public const string Port = "port";

    /// <summary>The <c>AddSite</c> value of <see cref="Port"/>: plain HTTP.</summary>
    public const string HttpPort = "80";

    /// <summary>The <c>AddSite</c> and <c>AddUser</c> field of the note.</summary>
    public const string NoteField = "ps";

    /// <summary>The <c>AddSite</c> field that asks for an FTP user.</summary>
    public const string Ftp = "ftp";

    /// <summary>The <c>AddSite</c> field that asks for a database.</summary>
    public const string Sql = "sql";

    /// <summary>The <c>AddSite</c> field of the character set of a database.</summary>
    public const string Codeing = "codeing";

    /// <summary>The <c>AddSite</c> value of <see cref="Codeing"/>.</summary>
    public const string Utf8 = "utf8";

    /// <summary>The value aaPanel reads as yes in <see cref="Ftp"/> and <see cref="Sql"/>.</summary>
    public const string True = "true";

    /// <summary>The value aaPanel reads as no in <see cref="Ftp"/> and <see cref="Sql"/>.</summary>
    public const string False = "false";

    /// <summary>The <c>AddSite</c> and <c>AddUser</c> field of the FTP user name.</summary>
    public const string FtpUsername = "ftp_username";

    /// <summary>The <c>AddSite</c> and <c>AddUser</c> field of the FTP password.</summary>
    public const string FtpPassword = "ftp_password";

    /// <summary>The <c>SetUserPassword</c> field of the new FTP password.</summary>
    public const string NewPassword = "new_password";

    /// <summary>The <c>AddUser</c> field that links an FTP user to a website.</summary>
    public const string FtpSiteId = "pid";

    /// <summary>The member of an <c>AddSite</c> answer that says the website was created.</summary>
    public const string SiteCreated = "siteStatus";

    /// <summary>The member of an <c>AddSite</c> answer that holds the new website's id.</summary>
    public const string CreatedSiteId = "siteId";

    /// <summary>The member of an <c>AddSite</c> answer that says the FTP user was created.</summary>
    public const string FtpCreated = "ftpStatus";

    /// <summary>The <c>SiteStart</c> and <c>SiteStop</c> field of the website's name.</summary>
    public const string SiteName = "name";

    /// <summary>The <c>DeleteSite</c> field of the website's name.</summary>
    public const string DeleteName = "webname";

    /// <summary>The <c>DeleteSite</c> field that asks to delete the FTP users of the website.</summary>
    public const string DeleteFtp = "ftp";

    /// <summary>The <c>DeleteSite</c> field that asks to delete the database of the website.</summary>
    public const string DeleteDatabase = "database";

    /// <summary>The <c>DeleteSite</c> field that asks to delete the website's folder.</summary>
    public const string DeletePath = "path";

    /// <summary>The value aaPanel reads as yes in the <c>DeleteSite</c> fields.</summary>
    public const string One = "1";

    /// <summary>The <c>SetPHPVersion</c> field of the website's name.</summary>
    public const string PhpSiteName = "siteName";

    /// <summary>The sentence of the request check for a signature that does not match the panel's key.</summary>
    public const string SignatureRejected = "Secret key verification failed";

    /// <summary>The sentence of the request check for an address that is not on the API's allow list.</summary>
    public const string AddressRejectedStart = "IP validation failed";

    /// <summary>The sentence of the request check after 20 failed checks in a row from one address.</summary>
    public const string LockedOut = "20 consecutive verification failures, prohibited for 1 hour";
}
