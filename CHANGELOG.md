# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - Unreleased

### Added

- First release of the aaPanel provisioning plugin on `Hostpanel.Sdk` 3.19.0 (`IProvisioningPanelPlugin`,
  `IProvisioningPanelPackagesPlugin` and `IProvisioningPanelAccountRulesPlugin`, which checks a user name and a domain
  with the same rules as the create, without contacting the panel).
- An account is an aaPanel website with an FTP user; its reference is `user@domain`. The package is the PHP version
  code of the website (`82` for PHP 8.2, `00` for a static website), and the package list is the PHP versions installed
  on the server.
- Create looks the account up first, so a repeat after a lost answer answers already applied and never makes a second
  website. A website the plugin made whose FTP user failed is completed on the repeat, and a refused FTP user removes the
  website the same call made.
- Suspend stops the website and unsuspend starts it; a website already in the wanted state is already applied.
- Terminate deletes the website with its FTP users, database and folder; an account that is gone is already applied.
- Change password sets the FTP password; passwords aaPanel would pass through a shell unchanged only are accepted.
- The account listing answers every FTP user linked to a website, on one page.
- The connection test signs a `GetSystemTotal` request and counts the websites; a rejected key, an address that is not
  on the API allow list, the one hour lock and a switched off API are an authentication failure. A server saved
  without a key answers `CredentialsMissing`, one with an unusable address or key `NotConfigured`; nothing is sent.
- Requests are signed with `request_time` and `request_token` (MD5 of the time and the MD5 of the key) in the body of a
  form POST, never in an address. The key is the server's `AccessHash` and is never logged or returned.
