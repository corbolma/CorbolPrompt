[Italiano](Home) · **English**

# CorbolPrompt

**CorbolPrompt** is a tabbed terminal for Windows 10/11 with an AI assistant and a built-in Lisp interpreter. Each tab runs a real shell:

- **PowerShell 7** and **Windows PowerShell**
- **Command Prompt** (cmd)
- **WSL** (Linux) and **Git Bash**, if installed
- **Lisp (CorbolPrompt)**: a small Common Lisp written for the app
- **WebLince**: a text web browser

Colors, full-screen programs (vi, less, edit...), scrollback, copy and paste all work. On top of that:

- **AI assistant**: explains errors and output and suggests commands, which you run with a click (Claude Code, Claude API, OpenAI-compatible services or a local model on the PC); with Claude Code, if you allow it, it can also search the internet
- **command undo**: next to each command the files it created, modified or deleted in the folder, with **↶ Undo** and the differences
- **every output becomes a table**: a command's output (PowerShell, `dir`, `tasklist`, JSON, CSV...) in a grid you can sort, filter, copy to Excel, chart, send to Lisp or to the assistant, without running it again
- **WebLince**, a text browser like Lynx in a tab: numbered links, search, main content only; the assistant summarizes, answers about and translates the page, and an **agent** can browse on its own for a task, in plain sight; from pages built by JavaScript it takes the data without running the JavaScript; `newspaper` makes a daily paper with today's news, chosen and summarized for your tastes
- **favorites**: the commands you reuse, with a description, suggested according to the tab's shell
- **Open in CorbolPrompt** in the right-click menu of folders in File Explorer
- tabs come back when you reopen the app, in their folders
- updates from GitHub, with SHA-256 verification

Interface in **English and Italian**; more languages can be added with a text file.

**[⬇ Download the latest version](https://github.com/corbolma/CorbolPrompt/releases/latest)**

## Pages
- [[Installation]]: how to install, update and uninstall
- [[User guide|User-guide]]: tabs, terminal, assistant, favorites, WebLince, keys
- [[AI assistant|AI-assistant]]: what you can ask, the AI commands, the services, what is sent
- [[Lisp guide|Lisp-guide]]: the language of the Lisp tab, with examples
- [[FAQ]]: SmartScreen, fonts, missing shells...
- [[Building and releasing|Building-and-releasing]]: for those who want to change the code

Found a problem or have an idea? [Open an issue](https://github.com/corbolma/CorbolPrompt/issues).
