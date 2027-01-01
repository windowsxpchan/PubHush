New look, same fix. PubHush has a new logo and colour, and the [README](https://github.com/windowsxpchan/PubHush#readme) now covers the risks, common problems and questions in much more detail.

How it changes Publisher hasn't changed, so if the message is already off, you don't need to do anything.

**New here?** PubHush turns off the "Publisher is retiring" message:

1. Download **PubHush.exe** below.
2. Close Publisher.
3. Open PubHush and click **Turn off the message**.

Good to know:

- Works with 64-bit Publisher, tested on version 16.0.19127.21032. If it doesn't recognise yours, it changes nothing.
- It only hides the message. It doesn't extend support or keep Publisher working. Save PDF or Word copies of files you care about.
- It changes `MSPUB.EXE`, so that file's Microsoft signature is no longer valid. **Undo** puts the original back.
- PubHush isn't code-signed, so Windows SmartScreen may show a warning.
