<p align="center">
  <img src="assets/banner.png" alt="PubHush: turns off Publisher's “retiring” message">
</p>

<p align="center">
  <a href="https://github.com/windowsxpchan/PubHush/releases/latest"><img src="https://img.shields.io/github/v/release/windowsxpchan/PubHush?color=b81456" alt="Latest release"></a>
  <a href="https://github.com/windowsxpchan/PubHush/actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/windowsxpchan/PubHush/build.yml?branch=main" alt="Build status"></a>
  <a href="https://github.com/windowsxpchan/PubHush/releases"><img src="https://img.shields.io/github/downloads/windowsxpchan/PubHush/total?color=b81456" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-b81456" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/Publisher-64--bit-b81456" alt="64-bit Publisher">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/windowsxpchan/PubHush?color=b81456" alt="MIT license"></a>
</p>

Since September 2026, Microsoft Publisher shows this every time it opens:

> **Publisher is retiring**
>
> Beginning October 2026, Microsoft Publisher will no longer be supported…

Clicking **Got it** doesn't stop it coming back, and we haven't found a setting that does. PubHush turns it off.

<p align="center">
  <img src="assets/window.png" alt="The PubHush window, with a Turn off the message button and an Undo button" width="500">
</p>

**On this page:** [Before you use it](#before-you-use-it) · [Use it](#use-it) · [Undo it](#undo-it) · [Supported versions](#supported-versions) · [If something goes wrong](#if-something-goes-wrong) · [Questions](#questions) · [How it works](#how-it-works) · [Command line](#command-line) · [Build it yourself](#build-it-yourself)

## Before you use it

PubHush changes one of Microsoft's program files. That's a reasonable thing to be careful about, so here is everything we'd want to know first.

### It only hides the message

- It doesn't extend Microsoft's support or bring security fixes.
- It doesn't activate Office or change your licence.
- **It won't keep Publisher working.** [Microsoft says](https://support.microsoft.com/en-us/publisher) Microsoft 365 subscribers will lose the ability to open and edit files in Publisher. PubHush can't prevent that.

### Save copies of your files now

Once the reminder is gone, it's easy to forget why it was there. Save PDF or Word copies of any Publisher files you care about while Publisher still opens them.

If you have a lot of them, [PressForge](https://github.com/windowsxpchan/PressForge) can turn a whole folder of `.pub` files into PDFs in one go, without changing the originals. It's a free, open-source page layout app by the same author as PubHush. Check the results against the originals, because [not everything converts perfectly](https://github.com/windowsxpchan/PressForge/blob/main/docs/COMPATIBILITY.md).

### Unsupported software gets riskier over time

Publisher no longer gets security fixes, so any flaw found from now on stays open. Be careful with `.pub` files from people you don't know, whether or not you use PubHush.

### The file's Microsoft signature stops being valid

Windows programs are signed so that changes can be detected, and PubHush makes a change. This means:

- Antivirus or work security software may flag or block the changed `MSPUB.EXE`.
- PCs that only allow signed programs may refuse to open Publisher.
- **Undo** brings back the original file with its valid signature.

### Ask first on a work or school computer

Changing program files may break your organisation's rules, and it can look suspicious to the people who watch for tampering. It may also go against Microsoft's licence terms, so check those if that matters to you.

### PubHush itself isn't code-signed

Windows SmartScreen may warn about an unknown publisher, and some antivirus tools distrust any program that edits another one. Don't ignore a warning just because a README tells you to. You can:

- read the source, which is two short files: [Patcher.cs](src/Patcher.cs) and [Program.cs](src/Program.cs)
- [check your download](#check-your-download) against its published checksum
- [build it yourself](#build-it-yourself) with tools already in Windows

### It has been tested on one version

See [Supported versions](#supported-versions). On that version, we checked that Publisher opens without the message. We haven't tested every Publisher feature with the changed file.

### Office updates can undo it

An Office update or repair may put a fresh `MSPUB.EXE` in place, and the message comes back. Run PubHush again if that happens. PubHush doesn't stay running and doesn't block updates.

## Use it

1. Download **PubHush.exe** from the [latest release](https://github.com/windowsxpchan/PubHush/releases/latest).
2. Save your work and close Publisher.
3. Open PubHush and click **Turn off the message**. Click **Yes** if Windows asks for administrator permission.

There is nothing to install. You can delete PubHush afterwards, but keep it if you might want **Undo**.

### Check your download

Each release includes `PubHush.exe.sha256`. Run this in PowerShell, in the folder you downloaded to, and compare the result with that file:

```powershell
Get-FileHash .\PubHush.exe
```

This shows that your download matches the release. It doesn't prove that the program is safe; the source code is there for that.

## Undo it

Close Publisher, open PubHush and click **Undo**. This puts back the original file, which PubHush saved as `MSPUB.EXE.original` in the same folder. Don't delete that file if you want to be able to undo.

If Publisher has been updated since, PubHush won't put an old backup over the newer version. You can always get a clean copy by repairing Office: **Settings > Apps > Installed apps**, find Office, then **Modify**.

## Supported versions

| Publisher | Status |
|---|---|
| 64-bit, 16.0.19127.21032 | Tested |
| Other 64-bit 16.0 versions | Should work if they contain the same check; not tested |
| 32-bit | Not supported |

Publisher 2016, 2019, 2021 and Microsoft 365 all call themselves version 16.0, but they don't all get the same updates. Some may not have the message at all. That's why PubHush looks for the check itself, not for a version number. If it doesn't recognise your copy, it says so and changes nothing.

To see your version in Publisher, go to **File > Account > About Publisher**.

If it works on a version that isn't listed, or is refused, please [open an issue](https://github.com/windowsxpchan/PubHush/issues) with your version number. Don't attach `MSPUB.EXE`, because it belongs to Microsoft.

## If something goes wrong

| What you see | What to do |
|---|---|
| **Publisher is still running** | Close it and wait a minute, because it can keep running after its window closes. If that doesn't help, end `MSPUB.EXE` in Task Manager. Save your work first. |
| **Publisher wasn't found** | Click **Browse** and pick `MSPUB.EXE`. It's usually in `C:\Program Files\Microsoft Office\root\Office16`. |
| **This file can't be changed** | The reason is shown underneath. Your copy may be 32-bit, or a version PubHush doesn't know. Nothing was changed. |
| **Administrator permission was not given** | Click the button again, then **Yes** when Windows asks. If you can't, ask whoever manages the computer. |
| The message came back | Office was probably updated or repaired. Run PubHush again. |
| Publisher won't open, or antivirus removed it | Click **Undo** in PubHush. If that doesn't work, repair Office. |
| **Undo** is greyed out | The message is already on, or there is no backup. Repairing Office gives you a clean copy. |

## Questions

**Does it send anything over the internet?**
No. PubHush has no network code.

**Does it run in the background or start with Windows?**
No. It makes the change and that's it.

**Does it change my `.pub` files?**
No. It only changes `MSPUB.EXE` and creates files next to it: the backup and, for a moment, the new version.

**Does it affect Word, Excel or the rest of Office?**
No. It only changes Publisher, and it refuses files that aren't Publisher.

**Why does it need administrator permission?**
Publisher is normally in Program Files, which Windows protects. PubHush only asks when you click a button and the file needs it.

**Why not use a registry setting?**
We tried. Publisher keeps a timer in the registry, but ignores it after the cut-off date. We also tried Office's own override settings for that date, and none of the formats we tried worked.

**What can I use instead of Publisher?**
One option is [PressForge](https://github.com/windowsxpchan/PressForge), also by PubHush's author. It opens `.pub` files from Publisher 97 to 2016, lets you edit them, and saves them as `.pub` again. It runs on 64-bit Windows, and you can [try it in your browser](https://windowsxpchan.github.io/PressForge/try/) first. Some effects can't be saved to `.pub` yet, so keep your originals.

**Will Publisher stop working if I don't use PubHush?**
PubHush makes no difference either way. That depends on your licence and on Microsoft.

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

The new file is written next to the original, read back to verify it, and then swapped in as a single step. **Undo** only uses the backup if it matches the installed version exactly, apart from those three bytes.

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

Releases are built from this repository by [GitHub Actions](.github/workflows/build.yml), not on someone's own computer. A build of your own won't have the same checksum, because the compiler stamps each one differently.

## License

[MIT](LICENSE), which means it comes with no warranty: you use it at your own risk.

PubHush is an unofficial project and isn't affiliated with or endorsed by Microsoft. It contains no Microsoft code. Microsoft, Office and Publisher are trademarks of Microsoft.
