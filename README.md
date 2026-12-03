# Hostpanel aaPanel plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A provisioning plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that runs websites on an aaPanel server. It is
owned and published by Innovayse. It is an external plugin: a separate .NET class library that references only the published
`Hostpanel.Sdk` package and implements `IProvisioningPanelPlugin`, with the optional package listing. It is not part of the
host.

- Plugin id: `aapanel`, type `Provisioning`, capabilities `provisioningPanel`, `provisioningPanelPackages` and `provisioningPanelAccountRules`, server module
  `aapanel`, manifest version 2.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Host: Hostpanel 0.12.0 or later, the first release that ships Hostpanel.Sdk 3.19.0 (`CredentialsMissing` and the account name rules).
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## Tested panel versions

| aaPanel | How it was checked |
|---|---|
| 7.65.0 (source of [aaPanel/aaPanel](https://github.com/aaPanel/aaPanel), `master` of 2026-12-02) | Every route, action, field, answer shape and sentence the plugin uses was read from the panel's source: `BTPanel/__init__.py` (routes and callable actions), `class/common.py` (`get_sk`, the request check), `class/panelApi.py` (the key), `class/panelSite.py`, `class/ftp.py`, `class/data.py`, `class/system.py`, `class/public/common.py`. The unit tests run against a fake panel that answers in those shapes. |
| Live server | **Not yet tested against a running aaPanel.** Run the checklist under "Before the first release" on an aaPanel 7.x server and add the version here. |

The official API page (<https://www.aapanel.com/docs/api/api-list.html>) and its PDF are marked unfinished by the vendor and
document only the signature and the website listing; everything else above comes from the source.

## Setting up a server

1. In aaPanel, open **Settings → API**, switch the API on and copy the **API key**.
2. Add the address Hostpanel's requests leave from to the API's **IP allow list**. aaPanel refuses every other address
   (`IP validation failed`), and after 20 failed checks in a row it locks the API for that address for one hour.
3. Keep the panel's interface language **English**: aaPanel translates its refusal sentences, and the plugin only acts on the
   English ones (see "How a failure is reported").
4. In Hostpanel, add the server with module `aapanel`:
   - host name of the panel, and the port of the panel (7800 when left empty);
   - HTTPS on when the panel uses SSL (Settings → Panel SSL);
   - the API key in the **access key / access hash** field (`PanelServerConnection.AccessHash`). No user name or password is
     needed: aaPanel's API has no user.
   - aaPanel ships a self signed certificate. The certificate is **validated by default**; if the panel keeps its self signed
     certificate, the operator must explicitly turn on "accept a self signed certificate" for that one server in Hostpanel,
     which the host applies to that host name and port only. Installing a real certificate on the panel is better.
5. Run **Test connection**.

The key is stored by the host with the server record (its secret fields are the host's to encrypt) and is never written by the plugin to a
log line, an exception message or a result.

## What it does

aaPanel is a single administrator server panel: it has **no hosting users, no resellers, no packages and no quotas**. The plugin
therefore maps the host's terms as follows.

| Host term | On aaPanel |
|---|---|
| Account | One website and the FTP user created with it. |
| Provisioning reference | `ftpuser@domain`, for example `acme01@example.test`. |
| Package | The PHP version code of the website: `82` for PHP 8.2, `74` for PHP 7.4, `00` for a static website. The product's package name must be one of these codes. |
| Account password | The FTP user's password. |
| Client reference | Written into the website's note (`ps`). |
| Suspend / unsuspend | Stop / start the website (a stopped website serves aaPanel's stop page). |

| Host operation | aaPanel API | Notes |
|---|---|---|
| Create account | `data/getData` (`sites`, `ftps`), `site/GetPHPVersion`, `site/AddSite`, `ftp/AddUser`, `site/DeleteSite` | The user name (3 to 32 letters, digits, `_`), the password, the domain, the package (a PHP version code installed on the server) and the client reference are checked first. The plugin looks up the website of the domain and the FTP user of the name: both present and linked is `AlreadyApplied`; an FTP user of the name elsewhere is `UsernameInvalid`; a website of the domain with another note is `DomainInvalid`; a website with this client's note and no FTP user (an earlier attempt whose FTP user failed) gets only the FTP user. `AddSite` is sent with `ftp=true`, `sql=false`, `port=80`, `type=PHP`, `type_id=0` and the folder `/www/wwwroot/{domain}`. aaPanel keeps a website whose FTP user failed; the plugin then calls `ftp/AddUser` itself and, when that is refused too, deletes the website it just made, so a refused create leaves nothing behind. |
| Suspend, unsuspend | `site/SiteStop`, `site/SiteStart` | The website's state is read first; a website already in the wanted state is `AlreadyApplied`. |
| Terminate | `site/DeleteSite` with `ftp=1`, `database=1`, `path=1` | Deletes the website, its FTP users, its linked database and its folder. An account that is not there is `AlreadyApplied`. |
| Change package | `site/GetPHPVersion`, `site/SetPHPVersion` | A website on the version is `AlreadyApplied`. A version that is not installed is refused as `PackageUnknown` before it is sent, because aaPanel writes any version into the web server configuration unchecked. |
| Change password | `ftp/SetUserPassword` | Sets the FTP user's password. |
| List accounts | `data/getData` (`sites`, `ftps`) | Every FTP user linked to a website, on one page with no cursor, with the website's state and PHP version. A website without an FTP user has no reference and is not listed. |
| List packages | `site/GetPHPVersion` | The installed PHP version codes; no limits (aaPanel has none). |
| Test connection | `system/GetSystemTotal`, `data/getData` (`sites`) | Version and number of websites. |
| Usage, single sign on | none | `NotSupported`: aaPanel reports no usage per website and has no login for a hosting client. |

Every operation looks the account up before it acts, and acts only when the reference's FTP user exists and is linked to the
website of the domain, so a website made by hand or for another customer is never touched.

### Request signing

Each request is a form POST to `/{route}?action={Action}` carrying `request_time` (Unix seconds) and
`request_token = md5(request_time + md5(api_key))`, both lower case hexadecimal, exactly as aaPanel's `get_sk` checks it. The
key never leaves the plugin and nothing secret is ever put in an address. The panel needs no session cookie for a signed
request.

### How a failure is reported

- A refusal sentence the plugin knows (`Requested PHP version does NOT exist!`, `The site you tried to add already exists!`,
  `User [..] exists!`, `Password must be at least [6] characters`, `Please install the Pure-FTPd service ...` and a few
  others, see `AaPanelRefusals`) is a `Refused` outcome with a `PanelRefusalReason`.
- `Secret key verification failed`, `IP validation failed ...`, the one hour lock and a redirect (aaPanel redirects to its login
  page when the API is switched off) stop the operation; the connection test reports `AuthenticationFailed`.
- A timeout, a connection failure, a server error, an answer that is not JSON, an answer from another host and any sentence the
  plugin does not recognise throw, so the host retries and **a service is never reported active on a guess**. A create whose
  answer was lost is found by the repeat and answered `AlreadyApplied`.
- The panel's sentences are never returned or logged; logs carry the action, the HTTP status and the kind of failure only.

## Vendor limits

These are limits of aaPanel itself, documented instead of worked around:

- **No packages or quotas.** The package is the PHP version. Disk, bandwidth, database and domain limits cannot be set.
- **No hosting users and no client login.** The account's login is its FTP user. There is no single sign on and no login
  details to show beyond FTP.
- **No usage figures per website** through the API.
- **Passwords pass through a shell.** aaPanel hands an FTP password to `pure-pw` in an unquoted shell here-document, so `$`, the
  back quote and the backslash would be expanded by the shell (and could run a command on the server). The plugin refuses
  such passwords, and any character outside printable ASCII or a space, with `PasswordRejected`. The host's password generator
  must avoid those characters. aaPanel also keeps FTP passwords in clear text in its database and lists them through
  `getData`; the plugin never reads that field.
- **Replayable signature.** aaPanel checks the token only against the time sent with it, with no time window and no record of
  used tokens, so a captured request could be replayed. The plugin sends the signature only in a POST body over the host's
  transport; keep HTTPS on and the IP allow list tight.
- **Translated sentences.** Refusals are translated to the panel's interface language; a panel in another language makes every
  refusal unrecognised (the host retries instead of reporting a reason).
- **Fixed sites folder.** The website folder is `/www/wwwroot/{domain}`, aaPanel's default. A panel with another sites folder
  still works, but new websites go to the default folder.
- **The listing reads every page.** aaPanel's listing has no stable cursor, so the plugin reads all websites and FTP users (100
  per page, at most 1000 pages) and answers one page.

## Before the first release

Run on an aaPanel 7.x server with the API on and the test host on the allow list, then record the version above:

1. Test connection: `Connected` with the panel version; a wrong key and a missing allow list entry give `AuthenticationFailed`.
2. Create with package `82`: the website and its FTP user exist, the note is the client reference; repeat: `AlreadyApplied`.
3. Suspend, suspend again, unsuspend: the stop page is served, then the website again.
4. Change package to an installed version and to one that is not installed (`PackageUnknown`).
5. Change the password and sign in by FTP with it.
6. List accounts and link one to a service.
7. Terminate: the website, its FTP user and its folder are gone; repeat: `AlreadyApplied`.

## Development

Build and test with the .NET 8 SDK (warnings are errors). See `rules/` for the conventions and `CONTRIBUTING.md` for the
workflow. The tests run against a fake aaPanel (`tests/.../Support/FakeAaPanel.cs`) and never touch the network.

## Marketplace listing

The cover and three screenshots are in `screenshots/` (1600 by 1000, WebP) and ship in the package; their editable SVG
sources are in `design/`. They are mockups of this plugin's own Hostpanel screens: the order to website flow, the server
settings and the accounts list. Only generic example data is shown.

## Brand assets

aaPanel publishes no brand or press page, so the images are the vendor's own, unaltered, taken from its website:

- The logo in `design/` (the wordmark, 293 by 60 pixels) is `https://www.aapanel.com/forum/assets/logo-kr3kouky.png`, served
  on the vendor's forum (`https://www.aapanel.com/forum/`). The design sources embed the exact bytes of that file as a
  base64 data URI in an `<image>`.
- The plugin icon (`assets/icon.png`, 48 by 48 pixels) is the 48 by 48 frame of the vendor's favicon,
  `https://www.aapanel.com/favicon.ico`, extracted pixel for pixel and saved as PNG. The favicon on the forum,
  `https://www.aapanel.com/forum/assets/favicon-xmv6bt7m.png`, is 64 by 55 and not square, so it is not used.

Nothing is redrawn, recolored or resized. The cover and the screenshots are rendered from the design sources at 1600 by 1000.
`BrandAssetsTests` pins the SHA-256 of the icon and of the logo bytes inside each design source. The aaPanel name and logo
belong to their owner and are used here only to identify the panel this plugin connects to; they are not licensed under this
repository's license.
