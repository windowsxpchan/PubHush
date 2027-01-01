<p align="center">
  <img src="assets/banner.png" alt="PubHush: turns off Publisher's “retiring” message">
</p>

<p align="center">
  <a href="https://github.com/windowsxpchan/PubHush/releases/latest"><img src="https://img.shields.io/github/v/release/windowsxpchan/PubHush?color=1f67c4" alt="Latest release"></a>
  <a href="https://github.com/windowsxpchan/PubHush/actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/windowsxpchan/PubHush/build.yml?branch=main" alt="Build status"></a>
  <a href="https://github.com/windowsxpchan/PubHush/releases"><img src="https://img.shields.io/github/downloads/windowsxpchan/PubHush/total?color=1f67c4" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-1f67c4" alt="Windows 10 and 11">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/windowsxpchan/PubHush?color=1f67c4" alt="MIT license"></a>
</p>

Since September 2026, Microsoft Publisher shows this every time it opens:

> **Publisher is retiring**
> Beginning October 2026, Microsoft Publisher will no longer be supported…

Clicking **Got it** doesn't stop it coming back, and there is no setting for it. PubHush turns it off.

<p align="center">
  <img src="assets/window.png" alt="The PubHush window, with a Turn off the message button and an Undo button" width="500">
</p>

## Use it

1. Download **PubHush.exe** from the [latest release](https://github.com/windowsxpchan/PubHush/releases/latest).
2. Close Publisher.
3. Open PubHush and click **Turn off the message**. Click **Yes** if Windows asks for administrator permission.

There is nothing to install, and PubHush doesn't stay running afterwards.

PubHush isn't code-signed, so Windows SmartScreen may warn you about an unknown publisher. If you'd rather not run a downloaded file, [build it yourself](#build-it-yourself).

## What it does and doesn't do

- **It only hides the message.** It doesn't extend support, bring security fixes, or change your Office licence.
- **It won't keep Publisher working.** [Microsoft says](https://support.microsoft.com/en-us/publisher) Microsoft 365 subscribers will lose the ability to open and edit files in Publisher. Save PDF or Word copies of anything you care about.
- **It changes `MSPUB.EXE`,** so that file's Microsoft signature is no longer valid. Antivirus or work security software may flag it. On a work computer, ask your IT team first.
- **Office updates and repairs can undo it.** Run PubHush again if the message comes back.

## Supported versions

| Publisher | Status |
|---|---|
| 64-bit, 16.0.19127.21032 | Tested |
| Other 64-bit 16.0 versions | Should work if they contain the same check; not tested |
| 32-bit | Not supported |

PubHush looks for the check itself, not for a version number. If it doesn't recognise your copy of Publisher, it says so and changes nothing.

## Undo it

Close Publisher, open PubHush and click **Undo**. This puts back the original file, which PubHush saved as `MSPUB.EXE.original` in the same folder.

If Publisher has been updated since, PubHush won't restore an old backup over the newer version. You can always get a clean copy by repairing Office: **Settings > Apps > Installed apps**, find Office, then **Modify**.

## How it works

Publisher has one small function that decides whether to show the message:

- Before 1 September 2026, it says yes once every 30 days.
- After that date, it says yes every time.

PubHush changes the first three bytes of that function so it always says no:

| | Bytes | Meaning |
|---|---|---|
| Before | `48 89 5C` | start of the date check |
| After | `33 C0 C3` | `xor eax, eax` / `ret`: return "no" |

To find it safely, PubHush requires all of the following, and stops if any of them fails:

- The file is a 64-bit Windows program that contains all four of the check's setting names, such as `RemovalTUICutOffDateYear`.
- Exactly one function uses all four.
- That function is called from exactly one place, which uses its yes/no answer straight away.
- The function starts with the bytes PubHush expects.

The new file is written next to the original, read back to verify it, and then swapped in as a single step.

## Command line

```
PubHush.exe --status  [path to MSPUB.EXE]
PubHush.exe --patch   [path to MSPUB.EXE]
PubHush.exe --restore [path to MSPUB.EXE]
```

Leave out the path to use the installed copy. `--patch` and `--restore` need an administrator prompt if Publisher is in Program Files. PubHush is a windowed app, so use `start /wait` in Command Prompt or `Start-Process -Wait` in PowerShell if you need the exit code.

| Exit code | Meaning |
|---|---|
| 0 | Done, or the message is already off |
| 1 | Something went wrong |
| 2 | Not a supported copy of Publisher |
| 3 | Publisher is still running |
| 4 | Administrator permission needed |
| 10 | `--status` only: the message is on |

## Build it yourself

Run `build.cmd`. It uses the C# compiler that comes with Windows, so there is nothing else to install. The result is `dist\PubHush.exe`.

Releases are built from this repository by [GitHub Actions](.github/workflows/build.yml), and each one includes a SHA-256 checksum.

## License

[MIT](LICENSE). PubHush is an unofficial project and isn't affiliated with or endorsed by Microsoft. It contains no Microsoft code. Microsoft and Publisher are trademarks of Microsoft.
