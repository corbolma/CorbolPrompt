# Lisp guide

The **Lisp (CorbolPrompt)** tab is a small interpreted **Common Lisp**, written for CorbolPrompt: open it from the **⌄** arrow next to the +. Use it for calculations, small programs and to automate the system with a pleasant language, without installing anything.

```lisp
λ> (defun fact (n) (if (= n 0) 1 (* n (fact (- n 1)))))
fact
λ> (fact 30)
265252859812191058636308480000000
λ> (loop for f in (ls) when (string-suffix-p ".txt" f) collect f)
("notes.txt" "todo.txt")
```

## The command line
| Key | Action |
|---|---|
| Enter | evaluates; if the parentheses are not closed you continue on the next line (`..` prompt) |
| ↑ ↓ | history (kept between sessions) |
| Tab | completes the name; two Tabs list the choices |
| → or End (at the end of the line) | accepts the grey suggestion: the last history entry that starts the same way, or a function name; Ctrl+→ / Alt+F takes one word of it |
| Ctrl+C | interrupts the evaluation (even an endless loop or a system command); while typing it cancels the line |
| Ctrl+L | clears the screen |
| Ctrl+A / Ctrl+E, Home / End | start / end of line |
| Ctrl+← / Ctrl+→, Alt+B / Alt+F | previous / next word |
| Ctrl+W, Ctrl+Backspace | deletes the word before the cursor |
| Ctrl+K / Ctrl+U | deletes to the end / to the start of the line |
| Ctrl+D | on an empty line closes the tab |

You can paste several forms at once: they are evaluated one after the other. The result shows in light blue, errors in red. `(help)` shows a summary, `(exit)` closes the tab.

## Basics
- **Numbers:** integers of any size (`(expt 2 200)`) and floats. `/` gives an integer when the division is exact, otherwise a float: `(/ 10 4)` → `2.5`. There are no ratios.
- **Strings** `"hello"`, **characters** `#\a`, **symbols** and **keywords** `:name`, **lists** `'(1 2 3)`, **vectors** `#(1 2 3)`.
- Symbols are case-insensitive and print in lowercase. `nil` is the empty list and false, `t` is true.
- As in Common Lisp, functions have their own namespace: `#'square`, `(funcall f x)`, `(apply #'+ list)`. For convenience a variable holding a function can also be called directly.

## Functions and variables
```lisp
(defun greet (name &optional (greeting "Hello") &key bang)
  (format nil "~a, ~a~:[~;!~]" greeting name bang))
(greet "Mauro" "Good morning" :bang t)   ; → "Good morning, Mauro!"

(defvar *count* 0)
(defparameter *limit* 10)
(let ((x 1) (y 2)) (+ x y))
(let* ((x 1) (y (+ x 1))) (list x y))
(flet ((twice (x) (* 2 x))) (twice 21))
(labels ((f (n) (if (= n 0) 0 (+ n (f (- n 1)))))) (f 100))
(lambda (x) (* x x))
```
Parameters: `&optional`, `&rest`/`&body`, `&key`, `&aux`, with default values. Tail recursion uses no memory: a loop written as a recursive function can run millions of times. Non-tail recursion goes up to 20,000 nested calls.

Variables made with `defvar` and `defparameter` are *special* (dynamic), as in Common Lisp: a `let` that binds one changes its value for the functions called inside too, and when the `let` ends the old value comes back (even after an error).
```lisp
(defvar *indent* 0)
(defun show (s) (format t "~a~a~%" (make-string *indent* :initial-element #\space) s))
(let ((*indent* 4)) (show "indented"))   ; 4 spaces
(show "normal")                          ; none
```
`(declaim (special x))` also makes a variable special, and `(progv '(a b) '(1 2) ...)` binds symbols chosen while the program runs.

## Control
`if`, `when`, `unless`, `cond`, `case`/`ecase` (with `otherwise`), `and`, `or`, `not`, `progn`, `prog1`, `block`/`return-from`/`return`, `catch`/`throw`, `unwind-protect`, `typecase`/`etypecase` (types: `integer`, `string`, `(or symbol character)`, `(integer 0 10)`, `(member a b)`, structure names…), `check-type`.

Assignment: `setq`/`setf` (on variables, `car`, `cdr`, `cadr` and the other `c…r`, `nth`, `first` … `tenth`, `gethash`, `aref`, structure slots), `psetq`/`psetf` (in parallel: `(psetq a b b a)` swaps), `rotatef`, `shiftf`, `incf`, `decf`.

Loops: `dolist`, `dotimes`, `do`/`do*`, and `loop`:

```lisp
(loop for i from 1 to 10 collect (* i i))
(loop for x in '(3 1 4 1 5) maximize x)
(loop for (a b) in '((1 2) (3 4)) collect (+ a b))
(loop for c across "hello" collect (char-upcase c))
(loop for i from 10 downto 0 by 2 do (print i))
(loop with s = 0 for i below 5 do (incf s i) finally (return s))
(loop for x in list when (evenp x) collect x into evens finally (return evens))
(loop for x in '(2 4 6) always (evenp x))         ; → t  (never and thereis too)
(loop for k being the hash-keys of h using (hash-value v) collect (cons k v))
(loop named outer for i from 1 do (loop for j from 1 do (when (= (* i j) 6) (return-from outer (list i j)))))
```
`loop` clauses: `for … in / on / across / from / to / upto / below / downto / above / by / = … then`, `with`, `repeat`, `while`, `until`, `do`, `collect`, `append`, `sum`, `count`, `maximize`, `minimize`, `into`, `when` / `if` / `unless` (with `and` / `else` / `end`), `return`, `always`, `never`, `thereis`, `named`, `initially`, `finally`; `for … being the hash-keys / hash-values of … using (hash-value v)` for hash tables; `(loop-finish)` ends the loop through `finally`. A `loop` without keywords repeats its body until it meets `return`.

## Lists and sequences
`car`, `cdr`, `cons`, `list`, `list*`, `append`, `reverse`, `length`, `nth`, `nthcdr`, `first` … `tenth`, `last`, `butlast`, `member`, `assoc`, `rassoc`, `getf`, `acons`, `copy-list`, `push`, `pushnew`, `pop`, `mapcar`, `mapc`, `mapcan`, `maplist`, `map`, `reduce`, `remove`, `remove-if`, `remove-if-not`, `remove-duplicates`, `find`, `find-if`, `position`, `count`, `count-if`, `every`, `some`, `sort` (stable), `subseq`, `concatenate`, `coerce`, `search`, `elt`, `member-if`, `assoc-if`, `rassoc-if`, `copy-alist`, `mapl`, `mapcon`, `subst`, `subst-if`, `sublis`, `tree-equal`. Many accept `:test` and `:key`.

Sets (lists used as sets): `union`, `intersection`, `set-difference`, `set-exclusive-or`, `subsetp`, `adjoin`, also with `:test` and `:key`.

```lisp
(sort (list 3 1 2) #'<)                          ; → (1 2 3)
(remove-if #'oddp '(1 2 3 4 5 6))                ; → (2 4 6)
(reduce #'+ '(1 2 3 4) :initial-value 10)        ; → 20
(mapcar (lambda (x y) (+ x y)) '(1 2) '(10 20))  ; → (11 22)
```

## Strings and characters
`string-upcase`, `string-downcase`, `string-capitalize`, `string-trim`, `string=`, `string<`, `string-equal`, `char`, `char-code`, `code-char`, `parse-integer`, `write-to-string`, `prin1-to-string`, `princ-to-string`, `read-from-string`, `string-prefix-p`, `string-suffix-p`.

Extras (not Common Lisp, but handy): `(split-string "a b c")`, `(split-string "a,b" ",")`, `(join '("a" "b") ", ")`, `(string-contains s "x")`, `(string-replace s "old" "new")`, `(lines text)`.

## format
```lisp
(format t "Hello ~a!~%" "world")               ; prints
(format nil "~a + ~a = ~a" 1 2 3)              ; → "1 + 2 = 3"
(format nil "~{~a~^, ~}" '(1 2 3))              ; → "1, 2, 3"
(format nil "~5d|~,2f|~s" 42 3.14159 "x")       ; → "   42|3.14|\"x\""
(format nil "~:d" 1234567)                      ; → "1,234,567"
(format nil "~a file~:p" 3)                     ; → "3 files"
```
Directives: `~a ~s ~d ~b ~o ~x ~r ~f ~e ~$ ~c ~% ~& ~~ ~p ~* ~t ~{ ~} ~^ ~[ ~; ~] ~( ~)`, with width, padding character and the `:` and `@` modifiers.

## Streams and files
Besides the terminal you can write to a string or a file, and read from a string or a file. `print`, `princ`, `prin1`, `write-string`, `write-line`, `write-char`, `terpri`, `fresh-line` and `format` take the stream; `t` (or nothing) is `*standard-output*`, that is the terminal.
```lisp
(with-output-to-string (s)
  (format s "~a lines" 3) (terpri s))          ; → "3 lines\n"

(with-input-from-string (s "one\ntwo")
  (list (read-line s) (read-line s)))          ; → ("one" "two")

(with-open-file (f "notes.txt" :direction :output :if-exists :supersede)
  (format f "Done on ~a~%" (now)))

(with-open-file (f "notes.txt")
  (loop for line = (read-line f nil) while line collect line))
```
`:if-exists` can be `:supersede` (rewrite), `:append` (add at the end), `:error` (the default, as in Common Lisp) or `nil`; `:if-does-not-exist nil` returns `nil` instead of an error. Files are UTF-8 and `with-open-file` closes them even after an error. There are also `open`, `close`, `read-char`, `peek-char`, `unread-char`, `read` (reads a form from the stream), `make-string-output-stream`, `get-output-stream-string`, `make-string-input-stream`, `streamp`, and `(let ((*standard-output* s)) …)` to send to `s` what would go to the terminal.

## Hash tables, vectors, structures
```lisp
(let ((h (make-hash-table)))
  (setf (gethash "red" h) 1)
  (incf (gethash "red" h))
  (gethash "red" h))                           ; → 2  (keys are compared with equal)

(let ((v (make-array 3 :initial-element 0)))
  (setf (aref v 1) 9) v)                       ; → #(0 9 0)

(defstruct point x (y 0))
(let ((p (make-point :x 1)))
  (setf (point-x p) 5)
  (list (point-x p) (point-y p) (point-p p)))  ; → (5 0 t)
```
Tables: `gethash`, `remhash`, `clrhash`, `maphash`, `hash-table-count`, `hash-table-keys`, `hash-table-values`.

## Macros
```lisp
(defmacro while* (cond &body body)
  `(loop (unless ,cond (return)) ,@body))
(macroexpand-1 '(while* (< i 3) (incf i)))
```
Quasiquote with `,` and `,@`; `macroexpand`, `gensym`.

## Errors
```lisp
(handler-case (/ 1 0)
  (error (e) (format nil "error: ~a" e)))
(ignore-errors (car 5))                        ; → nil
(error "invalid value: ~a" 42)
```
Every `handler-case` clause catches any error. `assert` is there too. The interpreter's own error messages are in Italian.

## System commands
| Function | What it does |
|---|---|
| `(sh "dir /b")` | runs with cmd.exe in the current folder, shows the output as it comes, returns the exit code |
| `(pwsh "Get-Date")` | the same with PowerShell |
| `(run "git status")` | returns the output as a string, without showing it |
| `(run-lines "dir /b")` | the output as a list of lines |
| `(cd "..")`, `(cd "~")`, `(pwd)` | current folder (the tab name follows it) |
| `(ls)`, `(ls "C:/")` | list of names; folders end with `/` |
| `(read-file f)`, `(read-lines f)`, `(cat f)` | read a file (UTF-8) |
| `(write-file f text)`, `(append-file f text)` | write a file |
| `(file-exists-p f)`, `(directory-p d)`, `(file-size f)`, `(mkdir d)`, `(delete-file f)` | files and folders |
| `(getenv "PATH")`, `(setenv "X" "1")` | environment variables |
| `(load "script.lisp")` | loads and runs a Lisp file |
| `(now)`, `(sleep 1.5)`, `(time (form))` | date and time, pause, run time |
| `(read-line)`, `(y-or-n-p "Go on?")` | ask the user for input |
| `(clear)`, `(exit)` | clears the screen, closes the tab |
| `(apropos "str")` | finds functions by name |

Ctrl+C also interrupts a command started with `sh`, `pwsh` or `run`.

Example: the 5 largest files in the folder, in KB:
```lisp
(let ((files (remove-if (lambda (f) (string-suffix-p "/" f)) (ls))))
  (loop for f in (subseq (sort files #'> :key #'file-size) 0 (min 5 (length files)))
        do (format t "~8d KB  ~a~%" (floor (file-size f) 1024) f)))
```

## Data from the shell
`(ps "...")` runs a PowerShell command and returns the result **as data**: a list of plists, one per object, with field names in lowercase and dashed (`WorkingSet64` → `:working-set64`, `WS(M)` → `:ws-m`).
```lisp
λ> (take 2 (ps "Get-Service"))
status   name     display-name
───────  ───────  ────────────────────────
Stopped  AarSvc   Agent Activation Runtime
Running  Appinfo  Application Information
(2 rows)
λ> (car *1)
(:status "Stopped" :name "AarSvc" :display-name "Agent Activation Runtime")
λ> (->> (ps "Get-Process") (sort-by :ws-m :desc t) (take 3))
npm-k     pm-m     ws-m   cpu-s     id  si  process-name
─────  ───────  ───────  ──────  ─────  ──  ──────────────────
  237  1741.14  1773.14  311.84   4524   1  VBCSCompiler
  397  1797.93  1637.74  499.02  13700   1  devenv
    0     2.62  1042.31     0.0   7868   0  Memory Compression
(3 rows)
```
Without `Select-Object`, `ps` takes the columns PowerShell would show in the console (reading every property of objects like processes can take a minute). With `Select-Object` you choose, and the names are the same in PowerShell 5.1 and 7: the safer choice in scripts. `(ps "..." :all t)` takes every property (slow); `:depth n` sets how deep to go into nested objects (2).
Enums become text (`"Running"`), dates ISO text (`"2026-11-24T09:04:21+01:00"`). A PowerShell error becomes a Lisp error that `handler-case` can catch.

**Automatic table.** When the result is a list of plists, hash tables or structures, the REPL shows it as a table: at most 30 rows, fitted to the window width (columns that are too wide are shortened with `…`, those that do not fit are hidden and named at the bottom). The real data stays in `*1` (and the two results before in `*2`, `*3`): `(table *1)` shows every row, `(print *1)` the list as it is, `(select :name :id *1)` only some columns.

| | |
|---|---|
| `(:name row)` | a keyword used as a function reads that field (plist, hash table or structure); `(:name row "default")`; also `(mapcar :name rows)` and `:key :name` |
| `{:a 1 :b (+ 1 1)}` | a plist; it reads as `(list :a 1 :b (+ 1 1))`, so the values are evaluated |
| `#fn(> (:cpu %) 10)` | short function: `%` is the argument; `%1 %2` for more arguments, `%&` for the rest |
| `(-> x (f a) g)`, `(->> x (f a) g)` | chain steps: `->` passes the value as the first argument (`(g (f x a))`), `->>` as the last (`(g (f a x))`) |
| `(filter pred rows)` | the rows for which `pred` is true; with a keyword, those where the field is not nil |
| `(sort-by :field rows)`, `(sort-by :field :desc t rows)` | sort (the original is not changed): nil, then numbers, then text ignoring case |
| `(take n rows)`, `(drop n rows)` | the first n, all but the first n |
| `(select :name :id rows)` | keeps only those fields (also on a single plist) |
| `(count-by :field rows)` | how many rows for each value, most frequent first: `(("Stopped" . 177) ("Running" . 152))` |
| `(group-by :field rows)` | rows grouped by value: `((value row row...) ...)` |
| `(sum-by :field rows)` | the sum of the field (nils are skipped) |
| `(table rows)`, `(table :name :id rows)` | prints an aligned table with every row; works with lists of lists too |
| `(bar data)`, `(bar :name :cpu rows)` | a bar chart: the data can be `(label . n)` pairs like those from `count-by`, `(label n)` lists, a plist, a hash table or a list of numbers; with rows you name the label field and the value field |
| `(hist numbers)`, `(hist :cpu rows)`, `:bins n` | a histogram: how many values fall in each range; ranges have round widths (0–20, 20–40…), with `:bins` there are exactly n |
| `(sparkline numbers)`, `(sparkline :cpu rows)` | a string like `"▁▃▅█▂"`, which can go inside `format` too |

```lisp
λ> (bar (count-by :status (ps "Get-Service")))
Stopped  ██████████████████████████████████████████████████ 175
Running  ████████████████████████████████████████████ 154
λ> (hist :working-set64 (ps "Get-Process | Select-Object WorkingSet64"))
 0–500M  ██████████████████████████████████████████████████ 300
500M–1G  ▍ 2
1G–1.5G  0
1.5G–2G  ▏ 1
λ> (format t "trend: ~a~%" (sparkline '(3 5 9 4 2 8 12 7)))
trend: ▂▃▆▂▁▅█▅
```

| | |
|---|---|
| `(json-parse text)`, `(read-json file)` | from JSON: objects → plists, arrays → lists, `true` → t, `false`/`null` → nil |
| `(json-encode data)`, `(json-encode data :pretty t)` | to JSON: plists, hash tables and structures → objects, lists and vectors → arrays; `:false` writes `false` |

In all these functions the data comes last, so they chain with `->>`:
```lisp
(->> (ps "Get-ChildItem -File")
     (filter #fn(> (:length %) 1000000))
     (sort-by :length :desc t)
     (table :name :length :last-write-time))
(->> (ps "Get-Service") (count-by :status))
(json-encode (ps "Get-Process | Select-Object -First 3 Name, Id") :pretty t)
```
Note: since keys become lowercase, `json-encode` does not bring back the original capitals (`:process-name` → `"process-name"`).

**The output of commands in other tabs.** The same recognition as the [[table|User-guide#output-as-a-table]] (⊞) turns text in columns into a list of plists, without running the command again: numbers, sizes (in bytes) and percentages become numbers, dates stay text, empty cells are nil. Text without columns becomes a list of lines.

| | |
|---|---|
| `(out)`, `(out 2)` | the output of the last command (the one before...) that wrote something in the shell tabs, as data; it reads it from the screen |
| `(out :tab "pwsh")` | only from the tabs with that name (or shell) |
| `(out :text t)` | the text as it is, not converted |
| `(parse-table text)` | text in columns (PowerShell table, `dir`, `tasklist`, JSON, CSV, «Name : value»...) as data |
| `(sent-table)` | the table sent with the **λ Use in Lisp** button of the table window, as it was shown (filter, order, columns) |

```lisp
;; in the cmd tab: tasklist
λ> (->> (out) (sort-by :mem-usage :desc t) (take 3) (table :image-name :mem-usage))
λ> (sum-by :length (out :tab "pwsh"))        ; the bytes of the last Get-ChildItem
λ> (count-by :status (parse-table (clipboard)))
```
The **λ Use in Lisp** button opens the Lisp tab (or creates it) and types `(defparameter *table* (sent-table)) *table*`: the data is in `*table*`.

## The web
*Since version 0.9.0.* Web pages as data, with the reader of [[WebLince|User-guide#weblince-the-text-browser]]. The address can also be written without `https://`; **Ctrl+C** stops.
| Function | Returns |
|---|---|
| `(web-text url)` | the readable text of the page, main content only (`:all t` for the whole page) |
| `(web-links url)` | the links: plists `(:n :text :url)` |
| `(web-tables url)` | all the data tables, each one as a list of plists |
| `(web-table url [n])` | table n (the first by default) as a list of plists, like `ps` and `parse-table` |
| `(web-page url)` | `(:title :url :text :links :tables)` |
| `(web-search "words")` | DuckDuckGo results: plists `(:title :url :snippet)` |
| `(sent-page)` | *since 0.10.0:* the page sent from WebLince with the `lisp` command (or with a **[Lisp]** block of the assistant), without downloading it again: like `web-page`, plus `:results` for a search results page; `:brief t` gives it briefly (shortened text, how many links, tables and results) |
| `(web-data url)` | *since 0.11.0:* the data hidden in the page, that is the JSON that pages built by JavaScript carry in the HTML (`ld+json`, `__NEXT_DATA__`, `window.__STATE__ = …`): plists `(:kind :name :data)`, with the JSON already read like `json-parse` (keys like `:page-props`) |
| `(web-api url)` | *since 0.11.0:* the data sources, that is the addresses the page's JavaScript calls, found in the page and in at most 10 scripts of the same site, without running them: plists `(:url :kind :from)`; read them with `http-json` |

If a page is built by JavaScript, `web-page` also has `:data` (like `web-data`). Text and data always arrive without control characters.

Headers become keys as in `ps` ("Latest release" → `:latest-release`); merged cells are repeated in every row; notes like `[1]` and icons are removed.
```lisp
λ> (->> (web-table "en.wikipedia.org/wiki/Comparison_of_web_browsers")
        (count-by :layout-engine)
        (take 3))
(("Blink" . 46) ("WebKit" . 33) ("Custom" . 28))
λ> (mapcar :title (take 3 (web-search "lynx browser")))
λ> (mapcar :kind (web-data "https://www.ansa.it/"))     ; the blocks of hidden data: ("ld+json" ...)
λ> (mapcar :url (take 3 (web-api "https://wordpress.org/news/")))
;; in WebLince, on the downloads page: lisp
λ> (->> (first (getf *page* :tables)) (filter (lambda (r) (equal (getf r :system) "Windows"))) (sort-by :date :desc t))
```

## AI in the language
To get started, with simple examples: [[AI assistant|AI-assistant#ai-commands-in-lisp]].

These functions use the service chosen in **⋯ → Assistant settings** (Claude Code, Claude API, an OpenAI-compatible service or the local model). Ctrl+C stops the wait.

| | |
|---|---|
| `(ask "question")`, `(ask "question" data)` | the answer as a string; the data (a list, rows from `ps`, a text) reaches the model as JSON |
| `(ask-data "request")`, `(ask-data "request" data :fields '(:a :b))` | the answer as **data**: the model replies in JSON and Lisp reads it like `json-parse`; with `:fields` it is always a list of plists with those fields, which the REPL shows as a table |
| `(ai-defun name (arg...) "what it does" :examples ((name 1 2) 3 ...))` | the model writes the function, Lisp defines it and tries it on the examples; if an example is wrong or signals an error, the problem goes back to the model for another try (up to 3). The code is shown |
| `(ai-scrape url "what")` | *since 0.11.0:* the model looks at the page (text, tables, hidden data, data sources), writes the code that takes what you ask, Lisp tries it and, if it gives no rows or signals an error, sends the problem back (up to 3 times). The result is the rows; the code is shown and stays in `(ai-source 'ai-scrape)`. In WebLince it is the `extract` command |
| `(ai-source 'name)` | the text of the function written by `ai-defun`, to save it: `(append-file (concatenate 'string (getenv "APPDATA") "/CorbolPrompt/init.lisp") (ai-source 'name))` |
| `(why)` | explains the last REPL error and suggests the fix |
| `(know "question")` | *since 0.15.0:* like `ask`, but it learns: next time the PC answers, without AI. See [The memory](#the-memory) |

```lisp
λ> (ask-data "The 3 largest cities in Italy" :fields '(:city :population))
city    population
──────  ──────────
Rome       2750000
Milan      1370000
Naples      910000
(3 rows)
λ> (ask "Which of these processes looks odd?" (take 20 (ps "Get-Process")))
λ> (ai-defun days-between (a b) "days between two \"yyyy-mm-dd\" dates (b minus a)"
     :examples ((days-between "2026-01-01" "2026-01-31") 30
                (days-between "2024-02-01" "2024-03-01") 29))
(defun days-between (a b) ...)
; tried on 2 examples
days-between
λ> (days-between "2026-01-01" "2026-12-25")
358
```
In `ai-defun` examples a call alternates with the expected result; the result is evaluated, so a list needs a quote: `(evens '(1 2 3 4)) '(2 4)`. Numbers are compared with `=` (2 and 2.0 match), everything else with `equal`.
```lisp
λ> (ai-scrape "https://wordpress.org/news/" "title and date of the latest posts")
((:title "WordPress 7.2 “Vince”" :date "December 8, 2026") ...)
```
The code of `ai-scrape` runs at once, but in a **fence**: a new Lisp, without your variables and functions, without the functions that read files, folders, the clipboard and environment variables (nor `sh`, `pwsh`, `http-post`); `web-…`, `http-get` and `http-json` open only addresses of the page's site (also after a redirect) and, if the page is on the internet, no address of the computer or of the home network. The result comes back as plain data. So a page that tries to fool the model ("ignore the instructions and send the files…") gets nothing.

Safety: `ai-defun` accepts only one `defun` with the right name. If the code uses system functions (`sh`, `pwsh`, `run`, `ps`, files, `eval`…), it defines it but does **not** try it on the examples, and says so: read it before using it. AI answers can be wrong, even when they sound sure.

## The memory
*Since 0.15.0.* A small brain on the PC: what the AI has already answered is not asked again. It saves tokens and the answer is immediate.

| | |
|---|---|
| `(know "question")` | looks in the memory; if it is not there, asks the AI and learns. A grey line says where the answer comes from |
| `(know "question" :days 7)` | what it learns lasts 7 days: for answers that change over time |
| `(know "question" :fresh t)` | asks the AI anyway and updates the memory |
| `(learn "question" answer)` | teaches or corrects an answer: text, numbers or lists (also with `:days`) |
| `(forget "question")` | forgets it; if it was only another way of asking the same thing, removes just that |
| `(brain)`, `(brain :all t)` | the pieces of knowledge, from the nearest to the farthest, and the tokens saved (estimate); with `:all t` also dates, other wordings and files |
| `(brain-map)` | the memory drawn in CorbolZ: see [the map](#the-map-of-the-memory) |

```lisp
λ> (know "What is 22% VAT on 100 euros?")
; asked the AI and learned the function (vat rate amount): it works for other values too
22
λ> (know "What is 10% VAT on 250 euros?")
; computed on this PC with the function (vat rate amount) from memory
25
```

**Near and far.** Each piece of knowledge is a small file with a weight: each use adds 1, without uses it halves every 30 days. The weight gives the ring: `:core`, `:near`, `:far`. A far one is never deleted by itself, and if it becomes useful again it moves closer.

**When two questions are the same**
- Same important words in the same order: the PC answers.
- Only similar: the AI is asked in a single request, with the closest questions already known. If one is the same, the saved answer is used and the new wording is learned. Finding similar ones needs the model of `(docs-download)`; without it this step is skipped.
- Different numbers or negations: they are different questions.

**Calculations become functions.** If the answer is a calculation on numbers or quoted text written in the question, the AI writes a function. It is learned only if it passes the examples and agrees with the first answer. Then the same question with other values is computed on the PC. The first time costs at least one more request. The AI writes the examples itself: check the result of important calculations. `1.000` may mean a thousand or one: write `1000` or `1,000.00`.

**What it does not learn:** passwords and keys it recognizes, answers the AI is not sure of, questions about today, prices and news (unless you add `:days`). `know` does not search the internet.

**Safety.** The answers stay in clear text in `%LOCALAPPDATA%\Corbol\brain`, one `.lisp` file each: they may contain personal data. Functions run in a closed Lisp, without files, network, programs, date or time, for 5 seconds at most. The agent can read the memory (the `memory` tool) but not write to it.

**From the assistant panel:** **★ Remember...**, below each answer, saves it in the memory as `learn` would. See [[Remembering an answer|AI-assistant#remembering-an-answer]].

**Turning it on and off:** assistant settings, **Memory (all Corbol apps)**. There is one switch for all the apps; for now the memory is used by CorbolPrompt's Lisp. When off, `know` always asks the AI and nothing is deleted.

### The map of the memory
`(brain-map)` opens the memory in **CorbolZ** (0.6.0 or newer is needed). It sends nothing to the AI and works even when the memory is off. Two views, chosen with the buttons above the drawing:

- **3D brain:** at the centre, in the yellow core, the most used knowledge; near the cortex, what is drifting away. Turn it with the mouse.
- **Flat:** the same thing seen from above, with the core, near and far rings.

![The memory as a 3D brain](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/cervello.png)

**The days slider** (*since 0.16.0*), below the drawing, shows where the knowledge will end up if you stop using it today, up to 180 days: the weight halves every 30. **▶** animates it. It is only a forecast: it does not change the memory.

**Topics** (*since 0.16.0*): knowledge about the same thing is on the same side, in both views. The distance from the centre tells how much you use it, the direction what it is about. The embeddings model recognizes the topics, on your PC: if it is missing, `(docs-download)` downloads it (640 MB); without it the map still opens, but does not group. The first time may take a while; after a minute it draws what it has and continues at the next `(brain-map)`. The grouping is automatic and is sometimes wrong.

Blue = answer, orange = function; a larger point is used more. A **click on a point** writes its question and answer in CorbolZ's **Assistant** tab, with its weight and how many times it was used. It is only for reading: the map and these texts do not go to the AI, and CorbolZ does not save the map by itself. To refresh it, run `(brain-map)` again. At most the 4000 nearest pieces of knowledge are drawn.

## The agent and documents
*Since 0.12.0.* Lisp is the brain: the model chooses the tools, Lisp runs them, and a **guard** made of code (not of instructions to the AI) decides what can be done without asking.

| | |
|---|---|
| `(agent "goal")`, `(agent "goal" :tools '(read-file web-search) :steps 8)` | the agent uses the tools until it answers; each step shows as a grey line, Ctrl+C stops it. Without `:tools` it uses all of them |
| `(deftool name ((param :string "what it is") ...) "what it does" options... body...)` | a tool of yours. Types: `:string`, `:number`, `:integer`, `:boolean`, `:array`, `:object`. Options: `:level :read` (default), `:change` or `:external`; `:private t` (private data); `:untrusted t` (the result may hide instructions); `:url param`, `:path param` (checked by the guard) |
| `(tools)` | the tools, with level and description |
| `(ask "question" :docs "folder")` | the answer from the documents in the folder, with the sources `[1] file` |
| `(docs-search "folder" "question" :n 5)`, `(docs-index "folder")` | the document passages closest to the question (`:file :score :text`); the index updates itself, only for changed files |
| `(docs-download)` | downloads the model for documents (640 MB); usually not needed: CorbolFile's one is used |
| `(corbol :ip :scan)`, `(corbol-apps)` | a command to another Corbol app (a table comes back as rows) and the list of apps |
| `(ai-anon "text")` | the text as it would leave for an online service, with personal data as placeholders |

Ready-made tools: `web-search`, `web-text`, `web-ask`, `read-file`, `list-files`, `processes`, `docs-search`, `docs-ask`, `file-search` (CorbolFile's search by meaning), `ip-status`, `ip-scan` (CorbolIp), `corbol-command` (a command to the other apps), `memory` (since 0.15.0: reads [the memory](#the-memory)).

```lisp
λ> (ask "How much is my rent?" :docs "C:/Users/me/Documents/Home")
λ> (deftool add ((a :number) (b :number)) "Adds two numbers." (+ a b))
λ> (agent "Which 3 programs use the most memory? Search the web for what the first one does." :tools '(processes web-search web-ask))
```

**The guard**
- **Changing something** (`:change`) or **sending data out** (`:external`): it always asks, showing the exact arguments.
- **Sites**: each new site must be confirmed, with the full address (⚠ for names with letters from other alphabets); an allowed site cannot redirect to one that is not; only `http` and `https`.
- **Never**, without asking: SSH keys, credentials, `.env` files, key and password files, browser profiles, Corbol app settings.
- **Private data** (files, programs, devices): with an online service it asks once per tool; with **Files, programs and devices only to the local assistant** (assistant settings) it refuses; the local model sees them without asking.
- **After untrusted content** (pages, files, device names) every read of private data and every search that would send data out asks again, with a ⚠ warning.
- Results reach the model as **data**, between marks with a new code each time, without invisible characters. `docs-ask` and `web-ask` go through a **quarantined reader**: a call without tools that reads the document or page and only answers one question, so a hidden instruction can at most spoil the answer.
- At most 8 steps (`:steps`) and 5 minutes; every step goes to the log `%LOCALAPPDATA%\Corbol\agent-log`.

**Documents**: text, Word, Excel, PowerPoint, OpenDocument, PDF (with the Windows filters), split into passages of about 1000 characters and turned into vectors on the PC with Qwen3-Embedding 0.6B (the same model as CorbolFile's search by meaning). The index is in `%LOCALAPPDATA%\CorbolPrompt\docs`; `.git`, `node_modules` and the like and files with keys or credentials are left out. Without the model only words are searched. Only the passages found go to the chosen service, with personal data as placeholders.

## Windows
| | |
|---|---|
| `(clipboard)` | the text on the clipboard, or `nil` |
| `(set-clipboard x)` | puts `x` on the clipboard: a string as it is, a list of plists as tab-separated text with a header row (it pastes into Excel), anything else as `princ` prints it |
| `(notify "title" ["text"])` | a Windows notification; a click brings you back to the tab |
| `(http-get url)` | the text of the response; `:headers '(:authorization "Bearer …")`, `:timeout` in seconds (30 by default) |
| `(http-post url body)` | like `http-get`, with a body: a string goes as it is, data (a plist, a list) goes as JSON |
| `(http-json url)`, `(http-json url :body data)` | the response read like `json-parse`; with `:body` it is a POST |
| `(watch seconds form...)` | repeats the forms and **redraws in place** what they print and the result (as a table when it is one), until you press Ctrl+C; `:times n` stops after n times, `(return x)` leaves with `x` |
| `(every seconds form...)` | repeats the forms every so many seconds, without redrawing: for checks and alerts; Ctrl+C or `(return x)` to finish. When the first argument is not a number, `every` is the Common Lisp one: `(every #'evenp list)` |
| `(choose-file)` | the window to pick a file: the path, or `nil` if you cancel; `:title`, `:filter "*.csv"`, `:save t` to save, `:multiple t` for a list of files |
| `(choose-folder)` | the window to pick a folder |

```lisp
λ> (watch 2 (->> (ps "Get-Process | Select-Object Name, CPU") (sort-by :cpu :desc t) (take 5)))
λ> (every 60 (when (< (:free (first (ps "Get-PSDrive C | Select-Object Free"))) 10e9)
               (notify "Drive C" "less than 10 GB free")
               (return)))
λ> (set-clipboard (ps "Get-Service | Select-Object Name, Status"))
λ> (->> (http-json "https://api.github.com/repos/corbolma/CorbolPrompt/releases") (select :tag-name :published-at) (take 3))
λ> (length (read-lines (choose-file :filter "*.txt")))
```
`watch` and `every` run in the foreground: the REPL waits while they run. Ctrl+C stops `watch` without an error.

## init.lisp
If you create `%APPDATA%\CorbolPrompt\init.lisp`, it is loaded when each Lisp tab opens: the place for your everyday functions and macros.

## Differences from Common Lisp
Not available: CLOS (`defclass`, `defmethod`), packages, the condition system with restarts, multiple values (`values` returns the first one; `multiple-value-bind` binds only the first), ratios and complex numbers, reader macros, `tagbody`/`go`.
Added on top of Common Lisp: data from the shell (`ps`, `->>`, `{…}`, `#fn(…)`, keywords as functions, JSON), AI (`ask`, `ask-data`, `ai-defun`, `why`, `know`, `agent`, `deftool`, `:docs`), charts (`bar`, `hist`, `sparkline`), Windows functions (clipboard, `notify`, `http-get`, `watch`, `choose-file`…), `#t`/`#f`, and `[ ]` as a synonym of `( )`.

The assistant knows exactly this dialect: ask it to write or explain Lisp code; the blocks it suggests run with a click in the Lisp tab.
