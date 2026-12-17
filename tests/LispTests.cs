// Test automatici del Lisp di CorbolPrompt.
// Si lanciano con test-lisp.bat, che compila questo file insieme ai sorgenti dell'app
// (non entra in CorbolPrompt.exe). Ogni controllo valuta un'espressione e confronta
// il risultato stampato (come lo stamperebbe il REPL) con quello atteso.
// Per aggiungere un controllo: Check("(espressione)", "risultato atteso");
// Un risultato atteso che comincia con "ERRORE: " vuol dire che ci si aspetta quell'errore.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text;
using Corbol;

namespace CorbolPrompt
{
    static class LispTests
    {
        static int fail, total;
        static Interp it;
        static StringBuilder term;
        static string section;

        static void Section(string name)
        {
            section = name;
            it = new Interp();
            term = new StringBuilder();
            it.Out = s => term.Append(s);
            it.Cwd = Path.GetTempPath();
        }

        static string Run(string code)
        {
            try { return Printer.Print(it.EvalString(code), true); }
            catch (Exception e) { it.ResetDepth(); return "ERRORE: " + e.Message; }
        }

        // expected == null: basta che non dia errore
        static void Check(string code, string expected)
        {
            total++;
            string got = Run(code);
            bool ok = expected == null ? !got.StartsWith("ERRORE: ") : got == expected;
            if (ok) return;
            fail++;
            Console.WriteLine("FALLITO [" + section + "] " + code.Replace("\n", " "));
            Console.WriteLine("    dato:   " + got.Replace("\n", "\\n"));
            if (expected != null) Console.WriteLine("    atteso: " + expected.Replace("\n", "\\n"));
        }

        // controlla ciò che il codice scrive sul terminale
        static void CheckOutput(string code, string expected)
        {
            term.Clear();
            string got = Run(code);
            total++;
            if (!got.StartsWith("ERRORE: ") && term.ToString() == expected) return;
            fail++;
            Console.WriteLine("FALLITO [" + section + "] output di " + code.Replace("\n", " "));
            Console.WriteLine("    dato:   " + (got.StartsWith("ERRORE: ") ? got : term.ToString().Replace("\n", "\\n")));
            Console.WriteLine("    atteso: " + expected.Replace("\n", "\\n"));
        }

        [STAThread]
        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Base();
            Dynamic();
            Lists();
            Types();
            Places();
            Streams();
            Loop();
            Data();
            PowerShellData();
            Tables();
            Ai();
            CorbolApps();
            AgentTests();
            DocsTests();
            Windows();
            GuideExamples();
            Hints();
            SentTests();
            Console.WriteLine(fail == 0 ? "TUTTI OK (" + total + " controlli)" : fail + " FALLITI su " + total);
            return fail == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------------------
        static void Base()
        {
            Section("base");
            Check("(+ 1 2 3)", "6");
            Check("(* 1.5 2)", "3.0");
            Check("(expt 2 100)", "1267650600228229401496703205376");
            Check("(- (expt 2 64) (expt 2 64))", "0");
            Check("(list (floor 7 2) (mod -7 2) (round 2.5))", "(3 1 2)");
            Check("(defun fact (n) (if (<= n 1) 1 (* n (fact (- n 1))))) (fact 20)", "2432902008176640000");
            Check("(fact 25)", "15511210043330985984000000");
            Check("(let ((x 1)) (let ((x 2) (y x)) (list x y)))", "(2 1)");
            Check("(defmacro doppio (x) `(* 2 ,x)) (doppio (+ 1 2))", "6");
            Check("(format nil \"~a + ~s = ~d\" 1 \"due\" 3)", "\"1 + \\\"due\\\" = 3\"");
            Check("(string-upcase \"àbc\")", "\"ÀBC\"");
            Check("(let ((h (make-hash-table :test #'equal))) (setf (gethash \"k\" h) 5) (gethash \"k\" h))", "5");
            Check("(handler-case (error \"boom ~a\" 1) (error (e) (format nil \"preso: ~a\" e)))", "\"preso: boom 1\"");
            Check("(car 5)", "ERRORE: non è un cons: 5");
            Check("(defun count-down (n) (if (= n 0) 'fatto (count-down (- n 1)))) (count-down 300000)", "fatto");
        }

        // ---------------------------------------------------------------------------
        static void Dynamic()
        {
            Section("variabili dinamiche");
            Run("(defvar *x* 1) (defun get-x () *x*)");
            Check("(let ((*x* 2)) (get-x))", "2");
            Check("(get-x)", "1");
            Check("(let ((*x* 2)) (setq *x* 3) (get-x))", "3");
            Check("*x*", "1");
            Check("(progn (ignore-errors (let ((*x* 9)) (error \"boom\"))) *x*)", "1");
            Check("(catch 'k (let ((*x* 5)) (throw 'k (get-x))))", "5");
            Check("*x*", "1");
            Check("(let ((*x* 10) (y *x*)) y)", "1");
            Check("(let* ((*x* 10) (y *x*)) y)", "10");
            Check("(defun with-x (*x*) (get-x)) (with-x 42)", "42");
            Check("*x*", "1");
            Check("(mapcar #'with-x '(7 8))", "(7 8)");
            Check("(defun deep (n) (if (= n 0) (get-x) (let ((*x* n)) (deep (- n 1))))) (deep 3)", "1");
            Check("(defun deep2 (n) (let ((*x* (+ *x* 1))) (if (= n 0) (get-x) (deep2 (- n 1))))) (deep2 4)", "6");
            Check("*x*", "1");
            Check("(dolist (*x* '(a b)) (get-x)) *x*", "1");
            Check("(let ((acc nil)) (dolist (*x* '(a b)) (push (get-x) acc)) acc)", "(b a)");
            Check("(defparameter *y* 'g) (defun get-y () *y*) (funcall (lambda () (let ((*y* 'l)) (get-y))))", "l");
            Check("*y*", "g");
            Check("(let ((z 1)) (let ((f (lambda () z))) (let ((z 2)) (funcall f))))", "1");
            Check("(progv '(*x*) '(77) (get-x))", "77");
            Check("*x*", "1");
            Check("(declaim (special *w*)) (setq *w* 'top) (defun get-w () *w*) (let ((*w* 'in)) (get-w))", "in");
            Check("(defun loopy () (loop for *x* from 1 to 3 collect (get-x))) (loopy)", "(1 2 3)");
            Check("*x*", "1");
            Check("(handler-case (with-x 1 2) (error () *x*))", "1");
            Check("(defvar *x* 99) *x*", "1");
            Check("(defparameter *y* 'nuovo) *y*", "nuovo");
        }

        // ---------------------------------------------------------------------------
        static void Lists()
        {
            Section("liste e insiemi");
            Check("(sort (union '(1 2 3) '(2 3 4)) #'<)", "(1 2 3 4)");
            Check("(sort (intersection '(1 2 3) '(2 3 4)) #'<)", "(2 3)");
            Check("(set-difference '(1 2 3 4) '(2 4))", "(1 3)");
            Check("(sort (set-exclusive-or '(1 2 3) '(2 3 4)) #'<)", "(1 4)");
            Check("(subsetp '(1 2) '(3 2 1))", "t");
            Check("(subsetp '(1 5) '(3 2 1))", "nil");
            Check("(sort (union '(\"a\") '(\"a\" \"b\") :test #'string=) #'string<)", "(\"a\" \"b\")");
            Check("(intersection '((a 1) (b 2)) '((b 9)) :key #'car)", "((b 2))");
            Check("(adjoin 1 '(1 2))", "(1 2)");
            Check("(adjoin 0 '(1 2))", "(0 1 2)");
            Check("(adjoin '(a 5) '((a 1)) :key #'car)", "((a 1))");
            Check("(subst 'x 'b '(a b (c b)))", "(a x (c x))");
            Check("(subst-if 0 #'numberp '(a 1 (b 2)))", "(a 0 (b 0))");
            Check("(sublis '((a . 1) (b . 2)) '(a (b c)))", "(1 (2 c))");
            Check("(member-if #'evenp '(1 3 4 5))", "(4 5)");
            Check("(member-if-not #'oddp '(1 3 4 5))", "(4 5)");
            Check("(assoc-if #'evenp '((1 . a) (2 . b)))", "(2 . b)");
            Check("(rassoc-if #'stringp '((1 . a) (2 . \"b\")))", "(2 . \"b\")");
            Check("(mapcon (lambda (l) (list (length l))) '(a b c))", "(3 2 1)");
            Check("(let ((r nil)) (mapl (lambda (l) (push (car l) r)) '(1 2 3)) r)", "(3 2 1)");
            Check("(copy-alist '((a . 1)))", "((a . 1))");
            Check("(tree-equal '(1 (2 \"x\")) '(1 (2 \"x\")) :test #'equal)", "t");
            Check("(tree-equal '(1 (2 3)) '(1 (2 4)))", "nil");
        }

        // ---------------------------------------------------------------------------
        static void Types()
        {
            Section("tipi");
            Check("(mapcar (lambda (x) (typecase x (integer 'int) (string 'str) ((or symbol character) 'sym-chr) (t 'altro))) (list 1 \"a\" 'b #\\c 1.5))", "(int str sym-chr sym-chr altro)");
            Check("(typecase 5 (string 's))", "nil");
            Check("(typecase 5 (integer))", "nil");
            Check("(etypecase 5 (string 's))", "ERRORE: etypecase: 5 non è di nessuno dei tipi (string)");
            Check("(typep (expt 2 100) 'integer)", "t");
            Check("(typep 5 '(integer 0 10))", "t");
            Check("(typep 50 '(integer 0 10))", "nil");
            Check("(typep 5 '(integer 0 *))", "t");
            Check("(typep 'a '(member a b))", "t");
            Check("(typep 3 '(and number (not float)))", "t");
            Check("(typep nil 'boolean)", "t");
            Check("(typep '(1) 'cons)", "t");
            Check("(typep 1.0 'double-float)", "t");
            Check("(typep :k 'symbol)", "t");
            Check("(defstruct punto x y) (typep (make-punto) 'punto)", "t");
            Check("(let ((x 5)) (check-type x integer) x)", "5");
            Check("(let ((x \"a\")) (check-type x integer))", "ERRORE: x vale \"a\", che non è di tipo integer");
        }

        // ---------------------------------------------------------------------------
        static void Places()
        {
            Section("setf e scambi");
            Check("(let ((a 1) (b 2) (c 3)) (rotatef a b c) (list a b c))", "(2 3 1)");
            Check("(let ((v (vector 1 2))) (rotatef (aref v 0) (aref v 1)) v)", "#(2 1)");
            Check("(let ((a 1) (b 2)) (list (shiftf a b 9) a b))", "(1 2 9)");
            Check("(let ((a 1) (b 2)) (psetq a b b a) (list a b))", "(2 1)");
            Check("(let ((l (list 1 2))) (psetf (car l) (cadr l) (cadr l) (car l)) l)", "(2 1)");
            Check("(let ((l (list 1 2 3 4))) (setf (cadr l) 'b (caddr l) 'c (cddr l) '(z)) l)", "(1 b z)");
            Check("(let ((l (list 1 2 3 4 5))) (setf (fourth l) 40 (fifth l) 50) l)", "(1 2 3 40 50)");
            Check("(let ((l (list (list 1 2)))) (setf (cadar l) 9) l)", "((1 9))");
        }

        // ---------------------------------------------------------------------------
        static void Streams()
        {
            Section("stream e file");
            string tmp = Path.Combine(Path.GetTempPath(), "corbol-lisp-test-" + Guid.NewGuid().ToString("N") + ".txt").Replace("\\", "/");
            try
            {
                Check("(with-output-to-string (s) (format s \"x=~a\" 1) (princ \"!\" s) (terpri s) (write-string \"fine\" s))", "\"x=1!\nfine\"");
                Check("(with-output-to-string (s) (print 'a s) (prin1 \"b\" s) (write-char #\\c s) (write-line \"d\" s) (fresh-line s) (fresh-line s))", "\"\na \\\"b\\\"cd\n\"");
                Check("(with-output-to-string (*standard-output*) (format t \"ciao\") (princ 1))", "\"ciao1\"");
                Check("(with-output-to-string (s) (write 'x :stream s))", "\"x\"");
                Check("(let ((s (make-string-output-stream))) (write-string \"ab\" s) (list (get-output-stream-string s) (get-output-stream-string s)))", "(\"ab\" \"\")");
                Check("(with-input-from-string (s \"uno\ndue\") (list (read-line s) (read-line s) (read-line s nil :fine)))", "(\"uno\" \"due\" :fine)");
                Check("(with-input-from-string (s \"ab\") (list (peek-char nil s) (read-char s) (read-char s) (read-char s nil nil)))", "(#\\a #\\a #\\b nil)");
                Check("(with-input-from-string (s \"(1 2) foo\") (list (read s) (read s) (read s nil :eof)))", "((1 2) foo :eof)");
                Check("(with-input-from-string (s \"\") (read-line s))", "ERRORE: read-line: fine dello stream");
                Check("(streamp (make-string-output-stream))", "t");
                Check("(with-open-file (f \"" + tmp + "\" :direction :output :if-exists :supersede) (format f \"riga 1~%\") (write-line \"riga 2\" f)) (read-file \"" + tmp + "\")", "\"riga 1\nriga 2\n\"");
                Check("(with-open-file (f \"" + tmp + "\" :direction :output :if-exists :append) (write-line \"riga 3\" f)) (with-open-file (f \"" + tmp + "\") (loop for l = (read-line f nil) while l collect l))", "(\"riga 1\" \"riga 2\" \"riga 3\")");
                Check("(with-open-file (f \"" + tmp + "\" :direction :output) (write-line \"x\" f))", "ERRORE: il file esiste già: " + Path.GetFullPath(tmp) + " (usa :if-exists :supersede o :append)");
                Check("(with-open-file (f \"" + tmp + ".nonce\" :if-does-not-exist nil) f)", "nil");
                Check("(with-open-file (f \"" + tmp + ".nonce\") f)", "ERRORE: file inesistente: " + Path.GetFullPath(tmp + ".nonce"));
                Check("(progn (ignore-errors (with-open-file (f \"" + tmp + "\" :direction :output :if-exists :supersede) (write-line \"parziale\" f) (error \"boom\"))) (read-file \"" + tmp + "\"))", "\"parziale\n\"");
                CheckOutput("(format t \"terminale\") (princ 1 t) (write-string \"!\")", "terminale1!");
            }
            finally { try { File.Delete(tmp); } catch { } }
        }

        // ---------------------------------------------------------------------------
        static void Loop()
        {
            Section("loop");
            Check("(loop for i from 1 to 5 collect (* i i))", "(1 4 9 16 25)");
            Check("(loop for x in '(1 2 3) sum x)", "6");
            Check("(loop for x in '(2 4 6) always (evenp x))", "t");
            Check("(loop for x in '(2 3 6) always (evenp x))", "nil");
            Check("(loop for x in '(1 3) never (evenp x))", "t");
            Check("(loop for x in '(1 4 5) thereis (and (evenp x) (* x 10)))", "40");
            Check("(loop for x in '(1 3) thereis (evenp x))", "nil");
            Check("(loop named esterno for i from 1 do (loop for j from 1 do (when (= (* i j) 6) (return-from esterno (list i j)))))", "(1 6)");
            Check("(loop for i from 1 collect i do (when (= i 3) (loop-finish)))", "(1 2 3)");
            Check("(loop for i from 1 do (when (> i 2) (loop-finish)) finally (return (* i 100)))", "300");
            Check("(let ((h (make-hash-table))) (setf (gethash 'a h) 1 (gethash 'b h) 2) (sort (loop for k being the hash-keys of h collect k) #'string<))", "(a b)");
            Check("(let ((h (make-hash-table))) (setf (gethash 'a h) 1 (gethash 'b h) 2) (loop for v being each hash-value in h sum v))", "3");
            Check("(let ((h (make-hash-table))) (setf (gethash 'a h) 1) (loop for k being the hash-keys of h using (hash-value v) collect (cons k v)))", "((a . 1))");
            Check("(let ((h (make-hash-table))) (setf (gethash nil h) 1) (loop for k being the hash-keys of h collect k))", "(nil)");
            Check("(handler-case (loop for i from 1 do (when (= i 2) (loop-finish))) (error () 'preso))", "nil");
            Check("(loop for x in '(1 2 3) for y = (* x x) collect y)", "(1 4 9)");
        }

        // ---------------------------------------------------------------------------
        static void Data()
        {
            Section("dati e JSON");
            // lettura del JSON: chiavi in kebab-case, array come liste
            Check("(json-parse \"{\\\"ProcessName\\\":\\\"x\\\",\\\"WorkingSet64\\\":123,\\\"WS(M)\\\":1.5,\\\"user_name\\\":\\\"\\\\u00e8\\\"}\")",
                "(:process-name \"x\" :working-set64 123 :ws-m 1.5 :user-name \"è\")");
            Check("(json-parse \"[1, -2.5e1, true, false, null, \\\"a\\\\nb\\\", [], {}]\")", "(1 -25.0 t nil nil \"a\nb\" nil nil)");
            Check("(json-parse \"123456789012345678901234567890\")", "123456789012345678901234567890");
            Check("(json-parse \"{\\\"PSComputerName\\\":1,\\\"CPU\\\":2,\\\"id\\\":3}\")", "(:ps-computer-name 1 :cpu 2 :id 3)");
            Check("(json-parse \"\\\"/Date(0)/\\\"\")", Printer.Print(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-ddTHH:mm:ss"), true));
            Check("(json-parse \"[1, 2\")", "ERRORE: JSON non valido (manca ',' o ']', al carattere 6)");
            Check("(json-parse \"{\\\"a\\\":1} x\")", "ERRORE: JSON non valido (testo in più dopo la fine, al carattere 9)");
            // scrittura
            Check("(json-encode '(:name \"a\" :list (1 2.5 \"x\") :ok t :no :false :niente nil :sub (:x 1)))",
                "\"{\\\"name\\\":\\\"a\\\",\\\"list\\\":[1,2.5,\\\"x\\\"],\\\"ok\\\":true,\\\"no\\\":false,\\\"niente\\\":null,\\\"sub\\\":{\\\"x\\\":1}}\"");
            Check("(json-encode \"a\\\"b\\nc\")", "\"\\\"a\\\\\\\"b\\\\nc\\\"\"");
            Check("(json-encode (vector 1 'sym :kw))", "\"[1,\\\"sym\\\",\\\"kw\\\"]\"");
            Check("(json-encode '((:a 1) (:a 2)) :pretty t)", "\"[\n  {\n    \\\"a\\\": 1\n  },\n  {\n    \\\"a\\\": 2\n  }\n]\"");
            Check("(let ((h (make-hash-table))) (setf (gethash :x h) 1) (json-encode h))", "\"{\\\"x\\\":1}\"");
            Check("(defstruct pt x y) (json-encode (make-pt :x 1 :y 2))", "\"{\\\"x\\\":1,\\\"y\\\":2}\"");
            Check("(json-parse (json-encode '((:a 1 :b (2 3)) (:a \"z\"))))", "((:a 1 :b (2 3)) (:a \"z\"))");

            // keyword come funzioni
            Check("(:name '(:name \"pippo\" :id 3))", "\"pippo\"");
            Check("(:manca '(:name \"pippo\") 'predefinito)", "predefinito");
            Check("(mapcar :id '((:id 1) (:id 2)))", "(1 2)");
            Check("(let ((h (make-hash-table))) (setf (gethash :k h) 9) (:k h))", "9");
            Check("(:y (make-pt :x 1 :y 2))", "2");
            Check("(:a 5)", "ERRORE: :a: 5 non è una plist, una tabella hash o una struttura");
            Check("(sort (list '(:n 2) '(:n 1)) #'< :key :n)", "((:n 1) (:n 2))");

            // sintassi {…} e #fn(…)
            Check("{:a 1 :b (+ 1 1)}", "(:a 1 :b 2)");
            Check("{}", "nil");
            Check("(:b {:a 1 :b 2})", "2");
            Check("(funcall #fn(+ % 1) 41)", "42");
            Check("(funcall #fn(list %1 %2 %&) 1 2 3 4)", "(1 2 (3 4))");
            Check("(funcall #fn(list % %2) 1 2)", "(1 2)");
            Check("(funcall #fn(+ 1 2))", "3");
            Check("(mapcar #fn(* % %) '(1 2 3))", "(1 4 9)");
            Check("(list #f #t)", "(nil t)");
            Check("'(a}", "ERRORE: parentesi chiusa di troppo");

            // -> e ->>
            Check("(-> 5 (- 1) (* 10))", "40");
            Check("(->> 5 (- 1) (* 10))", "-40");
            Check("(-> '(:a (:b 7)) :a :b)", "7");
            Check("(->> '(5 3 8 1) (filter #'oddp) (mapcar #fn(* % 10)))", "(50 30 10)");
            Check("(macroexpand-1 '(->> x (f a) g))", "(g (f a x))");

            // funzioni sulle righe
            Run("(defparameter *r* '((:name \"b\" :cpu 10) (:name \"a\" :cpu 30) (:name \"c\" :cpu 20) (:name \"a\" :cpu 5)))");
            Check("(mapcar :cpu (sort-by :cpu *r*))", "(5 10 20 30)");
            Check("(mapcar :cpu (sort-by :cpu *r* :desc t))", "(30 20 10 5)");
            Check("(mapcar :cpu (sort-by :cpu :desc t *r*))", "(30 20 10 5)");
            Check("(mapcar :name (sort-by :name *r*))", "(\"a\" \"a\" \"b\" \"c\")");
            Check("(sort-by #'identity '(3 nil \"B\" 1 \"a\"))", "(nil 1 3 \"a\" \"B\")");
            Check("(mapcar :cpu *r*)", "(10 30 20 5)");   // sort-by non modifica i dati
            Check("(take 2 '(1 2 3))", "(1 2)");
            Check("(take 9 '(1 2))", "(1 2)");
            Check("(drop 2 '(1 2 3))", "(3)");
            Check("(take 2 \"ciao\")", "\"ci\"");
            Check("(count-by :name *r*)", "((\"a\" . 2) (\"b\" . 1) (\"c\" . 1))");
            Check("(mapcar #fn(cons (car %) (length (cdr %))) (group-by :name *r*))", "((\"b\" . 1) (\"a\" . 2) (\"c\" . 1))");
            Check("(sum-by :cpu *r*)", "65");
            Check("(sum-by :manca *r*)", "0");
            Check("(select :name *r*)", "((:name \"b\") (:name \"a\") (:name \"c\") (:name \"a\"))");
            Check("(select :cpu :name '(:name \"x\" :cpu 1 :altro 2))", "(:cpu 1 :name \"x\")");
            Check("(select \"name\" *r*)", "ERRORE: select: i campi vanno indicati come keyword (:nome), non \"name\"");
            Check("(plist-keys '(:a 1 :b 2))", "(:a :b)");
            Check("(list (plistp '(:a 1)) (plistp '(:a)) (plistp '(1 2)) (plistp nil))", "(t nil nil nil)");
            Check("(->> *r* (filter #fn(> (:cpu %) 8)) (sort-by :cpu :desc t) (take 2) (mapcar :name))", "(\"a\" \"c\")");

            // tabella
            CheckOutput("(table '((:name \"b\" :cpu 10) (:name \"aaa\" :cpu 5)))",
                "\x1b[1mname  cpu\x1b[0m\n\x1b[2m────  ───\x1b[0m\nb      10\naaa     5\n\x1b[2m(2 rows)\x1b[0m\n");
            CheckOutput("(table :cpu '((:name \"b\" :cpu 10)))", "\x1b[1mcpu\x1b[0m\n\x1b[2m───\x1b[0m\n 10\n");
            CheckOutput("(table '((1 \"x\") (22 \"yy\")))", " 1  x\n22  yy\n\x1b[2m(2 rows)\x1b[0m\n");
            CheckOutput("(table '((:d \"2026-11-24T09:04:21.757+01:00\" :v nil)))", "\x1b[1md                 v\x1b[0m\n\x1b[2m────────────────  ─\x1b[0m\n2026-11-24 09:04\n");
            CheckOutput("(table nil)", "\x1b[2m(no rows)\x1b[0m\n");
            CheckOutput("(table '((:a 1) nil (:b 2)))", "\x1b[1ma  b\x1b[0m\n\x1b[2m─  ─\x1b[0m\n1\n\n   2\n\x1b[2m(3 rows)\x1b[0m\n");

            // larghezza del terminale: si stringono le colonne larghe, poi si nascondono le ultime
            it.TermCols = 21;
            CheckOutput("(table '((:id 1 :testo \"una descrizione lunga\")))", "\x1b[1mid  testo\x1b[0m\n\x1b[2m──  ────────────────\x1b[0m\n 1  una descrizione…\n");
            it.TermCols = 12;
            CheckOutput("(table '((:aaaa 1 :bbbb 2 :cccc 3)))", "\x1b[1maaaa  bbbb\x1b[0m\n\x1b[2m────  ────\x1b[0m\n   1     2\n\x1b[2m(1 hidden columns: cccc)\x1b[0m\n");
            it.TermCols = 0;
            // table non fa stampare nil al REPL; i risultati normali sì
            Run("(table '((:a 1)))"); CheckValue("QuietResult dopo table", it.QuietResult, true);
            it.QuietResult = false; Run("(+ 1 2)"); CheckValue("QuietResult dopo (+ 1 2)", it.QuietResult, false);

            // tabella automatica del REPL: solo per liste di plist, tabelle hash o strutture
            CheckValue("AutoTable di (1 2)", it.AutoTable(it.EvalString("'(1 2)")), null);
            CheckValue("AutoTable di una plist sola", it.AutoTable(it.EvalString("'(:a 1 :b 2)")), null);
            CheckValue("AutoTable di nil", it.AutoTable(null), null);
            CheckValue("AutoTable di liste miste", it.AutoTable(it.EvalString("'((:a 1) 5)")), null);
            CheckValue("AutoTable di plist", it.AutoTable(it.EvalString("'((:a 1) (:a 22))")), "\x1b[1m a\x1b[0m\n\x1b[2m──\x1b[0m\n 1\n22\n\x1b[2m(2 rows)\x1b[0m\n");
            CheckValue("AutoTable di strutture", it.AutoTable(it.EvalString("(list (make-pt :x 1 :y 2))")), "\x1b[1mx  y\x1b[0m\n\x1b[2m─  ─\x1b[0m\n1  2\n");
            string many = (string)it.AutoTable(it.EvalString("(loop for i from 1 to 40 collect (list :n i))"));
            CheckValue("AutoTable di 40 righe", many.EndsWith("\n30\n\x1b[2m(showing 30 of 40 rows, all of them: (table *1))\x1b[0m\n"), true);

            // grafici di testo (TermCols 17: le barre restano corte)
            Func<int, string, string> bars = (n, part) => "\x1b[36m" + new string('█', n) + part + "\x1b[0m ";
            it.TermCols = 17;
            CheckOutput("(bar '((\"a\" . 4) (\"bb\" . 2)))", "a   " + bars(10, "") + "4\nbb  " + bars(5, "") + "2\n");
            CheckOutput("(bar '(3 1))", bars(14, "") + "3\n" + bars(4, "▋") + "1\n");
            CheckOutput("(bar '((\"x\" -2) (\"y\" nil)))", "x  \x1b[31m" + new string('█', 10) + "\x1b[0m -2\ny\n");
            CheckOutput("(bar '(:a 2 :b 1))", "a  " + bars(11, "") + "2\nb  " + bars(5, "▌") + "1\n");
            CheckOutput("(bar :n :v '((:n \"p\" :v 1) (:n \"q\" :v 0)))", "p  " + bars(11, "") + "1\nq  0\n");
            CheckOutput("(bar (count-by :s '((:s \"on\") (:s \"off\") (:s \"on\"))))", "on   " + bars(10, "") + "2\noff  " + bars(5, "") + "1\n");
            Check("(bar '((:a 1)))", "ERRORE: bar: per righe di dati indica i campi, per esempio (bar :name :cpu righe)");
            Check("(bar '(1 \"x\"))", "ERRORE: bar: non so disegnare \"x\"; servono numeri, coppie (etichetta . n) o liste (etichetta n)");
            CheckOutput("(bar nil)", "\x1b[2m(no data)\x1b[0m\n");
            Run("(bar '(1))"); CheckValue("QuietResult dopo bar", it.QuietResult, true);
            CheckOutput("(hist '(1 2 2 3 3 3))", "1  " + bars(3, "▋") + "1\n2  " + bars(7, "▍") + "2\n3  " + bars(11, "") + "3\n");
            CheckOutput("(hist :bins 2 '(0 10 5 1))", " 0–5  " + bars(10, "") + "2\n5–10  " + bars(10, "") + "2\n");
            CheckOutput("(hist '(0 7 15 23 31 40 48 55))", " 0–20  " + bars(10, "") + "3\n20–40  " + bars(6, "▋") + "2\n40–60  " + bars(10, "") + "3\n");
            CheckOutput("(hist '(0 2500000 3000000))", " 0–1M  " + bars(5, "") + "1\n1M–2M  0\n2M–3M  " + bars(10, "") + "2\n");
            CheckOutput("(hist :x '((:x 5) (:x 5) (:x nil)))", "5  " + bars(11, "") + "2\n");
            CheckOutput("(hist nil)", "\x1b[2m(no data)\x1b[0m\n");
            it.TermCols = 0;
            Check("(sparkline '(1 2 3 4 5 6 7 8))", "\"▁▂▃▄▅▆▇█\"");
            Check("(sparkline '(5 5))", "\"▄▄\"");
            Check("(sparkline '(1 nil 3))", "\"▁ █\"");
            Check("(sparkline :v '((:v 0) (:v 10)))", "\"▁█\"");
            Check("(sparkline #(2.5 0.5))", "\"█▁\"");
            Check("(sparkline '(1 \"x\"))", "ERRORE: sparkline: il valore \"x\" non è un numero");
        }

        // ---------------------------------------------------------------------------
        // Windows: appunti (solo la conversione in testo, per non toccare gli appunti veri), notify, http con un
        // server locale, watch ed every. choose-file e choose-folder aprono una finestra: non si provano qui.

        // Un server HTTP minimo su 127.0.0.1: risponde secondo il percorso
        static int StartServer()
        {
            var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            var th = new System.Threading.Thread(() =>
            {
                while (true)
                {
                    var client = listener.AcceptTcpClient();
                    try
                    {
                        var stream = client.GetStream();
                        var head = new StringBuilder();
                        while (!head.ToString().EndsWith("\r\n\r\n")) { int b = stream.ReadByte(); if (b < 0) break; head.Append((char)b); }
                        var lines = head.ToString().Split(new[] { "\r\n" }, StringSplitOptions.None);
                        var first = lines[0].Split(' ');
                        string method = first[0], path = first.Length > 1 ? first[1] : "/";
                        int length = 0; string test = "", ctype = "";
                        foreach (var l in lines)
                        {
                            int c = l.IndexOf(':');
                            if (c < 0) continue;
                            string k = l.Substring(0, c).Trim().ToLowerInvariant(), v = l.Substring(c + 1).Trim();
                            if (k == "content-length") length = int.Parse(v);
                            if (k == "x-test") test = v;
                            if (k == "content-type") ctype = v;
                        }
                        var body = new byte[length];
                        for (int got = 0; got < length; ) { int n = stream.Read(body, got, length - got); if (n <= 0) break; got += n; }
                        string status = "200 OK", type = "text/plain; charset=utf-8", text;
                        if (path == "/text") text = "ciao è";
                        else if (path == "/json") { type = "application/json"; text = "{\"Name\":\"x\",\"N\":[1,2]}"; }
                        else if (path == "/echo") text = method + "|" + Encoding.UTF8.GetString(body) + "|" + test + "|" + ctype;
                        else if (path == "/slow") { System.Threading.Thread.Sleep(3000); text = "tardi"; }
                        else { status = "404 Not Found"; text = "manca"; }
                        var bytes = Encoding.UTF8.GetBytes(text);
                        var resp = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: " + type + "\r\nContent-Length: " + bytes.Length + "\r\nConnection: close\r\n\r\n");
                        stream.Write(resp, 0, resp.Length);
                        stream.Write(bytes, 0, bytes.Length);
                        stream.Flush();
                    }
                    catch { }
                    finally { client.Close(); }
                }
            }) { IsBackground = true };
            th.Start();
            return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        }

        // parse-table, out e sent-table: il testo dei comandi come dati (TableParse)
        static void Tables()
        {
            Section("Tabelle");
            var prev = System.Threading.Thread.CurrentThread.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("it-IT");
            it.Intern("*t*").Value = "Nome         Citta  Eta   Saldo\n----         -----  ---   -----\nMario Rossi  Roma    34 1234,50\nAnna Bianchi Milano  41  -87,25\n";
            Check("(parse-table *t*)", "((:nome \"Mario Rossi\" :citta \"Roma\" :eta 34 :saldo 1234.5) (:nome \"Anna Bianchi\" :citta \"Milano\" :eta 41 :saldo -87.25))");
            Check("(sum-by :eta (parse-table *t*))", "75");
            // dimensioni in byte, celle vuote nil, nomi uguali distinti, date come testo
            it.Intern("*tl*").Value = "Nome immagine   PID Utilizzo mem\n============= ===== ============\ncmd.exe        3088      6.384 K\npwsh.exe       4410\n";
            Check("(parse-table *tl*)", "((:nome-immagine \"cmd.exe\" :pid 3088 :utilizzo-mem 6537216) (:nome-immagine \"pwsh.exe\" :pid 4410 :utilizzo-mem nil))");
            Check("(parse-table \"[{\\\"a\\\":1,\\\"A\\\":2,\\\"d\\\":\\\"18/11/2026 17:05\\\"}]\")", "((:a 1 :a-2 2 :d \"18/11/2026 17:05\"))");
            Check("(parse-table \"solo testo\nsenza colonne\")", "(\"solo testo\" \"senza colonne\")");
            // out: senza l'app un errore chiaro; con l'app passa da OutHook
            Check("(out)", "ERRORE: out: funziona solo nelle schede di CorbolPrompt");
            string asked = null;
            it.OutHook = (n, tab) => { asked = n + "|" + tab; return n == 1 ? (string)it.Intern("*t*").Value : null; };
            Check("(length (out))", "2");
            // length dà sempre un intero che si confronta e si somma (prima per le stringhe era un int di C#: «non è un numero»)
            Check("(list (< 0 (length \"ab\")) (+ 1 (length \"ab\")) (< 0 (length #(1 2))) (type-of (length \"ab\")))", "(t 3 t integer)");
            CheckValue("OutHook", asked, "1|");
            Check("(:nome (car (out :tab \"pwsh\")))", "\"Mario Rossi\"");
            CheckValue("OutHook con la scheda", asked, "1|pwsh");
            Check("(subseq (out :text t) 0 4)", "\"Nome\"");
            Check("(out 3)", "ERRORE: out: non c'è un 3° comando con dell'output nelle schede della shell");
            Check("(out 0)", "ERRORE: out: il numero va da 1 (l'ultimo comando) in su");
            it.OutHook = null;
            Check("(sent-table)", "ERRORE: sent-table: nessuna tabella; apri l'output di un comando come tabella (⊞) e premi «Usa nel Lisp»");
            it.SentTableHook = () => TableParse.Parse((string)it.Intern("*t*").Value);
            Check("(mapcar :citta (sent-table))", "(\"Roma\" \"Milano\")");
            it.SentTableHook = null;
            System.Threading.Thread.CurrentThread.CurrentCulture = prev;
        }

        static void Windows()
        {
            Section("Windows");
            // appunti: righe di dati come testo separato da tabulazioni, che si incolla in Excel
            CheckValue("ClipboardText di righe", it.ClipboardText(it.EvalString("'((:name \"a\" :n 1) (:name \"b\" :x 2))")), "name\tn\tx\r\na\t1\t\r\nb\t\t2\r\n");
            CheckValue("ClipboardText di liste", it.ClipboardText(it.EvalString("'((1 \"x y\") (2 nil))")), "1\tx y\r\n2\t\r\n");
            CheckValue("ClipboardText di una stringa", it.ClipboardText("riga1\nriga2"), "riga1\nriga2");
            CheckValue("ClipboardText di numeri", it.ClipboardText(it.EvalString("'(1 2)")), "1\r\n2\r\n");
            CheckValue("ClipboardText di una plist", it.ClipboardText(it.EvalString("'(:a 1)")), "(:a 1)");

            // notify: senza l'app diventa una riga di testo; con l'app passa da NotifyHook
            CheckOutput("(notify \"Fatto\" \"backup finito\")", "\x1b[93m🔔 Fatto — backup finito\x1b[0m\n");
            string notified = null;
            it.NotifyHook = (t, x) => notified = t + "|" + x;
            Check("(notify \"Ciao\" 42)", "nil");
            CheckValue("NotifyHook", notified, "Ciao|42");
            it.NotifyHook = null;

            // http, con un server locale
            int port = StartServer();
            it.EvalString("(defparameter *u* \"http://127.0.0.1:" + port + "\")");
            Check("(http-get (format nil \"~a/text\" *u*))", "\"ciao è\"");
            Check("(http-json (format nil \"~a/json\" *u*))", "(:name \"x\" :n (1 2))");
            Check("(http-post (format nil \"~a/echo\" *u*) \"corpo\" :headers '(:x-test \"sì\"))", "\"POST|corpo|sì|text/plain; charset=utf-8\"");
            Check("(http-post (format nil \"~a/echo\" *u*) '(:a 1))", "\"POST|{\\\"a\\\":1}||application/json\"");
            Check("(http-get (format nil \"~a/echo\" *u*) :headers '(:content-type \"text/csv\"))", "\"GET|||text/csv\"");
            Check("(http-json (format nil \"~a/json\" *u*) :body '(:q 1))", "(:name \"x\" :n (1 2))");
            Check("(http-get (format nil \"~a/nulla\" *u*))", "ERRORE: http: 404 Not Found: manca (GET http://127.0.0.1:" + port + "/nulla)");
            Check("(http-get (format nil \"~a/slow\" *u*) :timeout 0.5)", "ERRORE: http: no answer within 0.5 s (GET http://127.0.0.1:" + port + "/slow)");
            Check("(http-get \"ftp://x\")", "ERRORE: http: indirizzo non valido (serve http:// o https://): ftp://x");
            Check("(http-get *u* :headers 5)", "ERRORE: http: :headers va dato come plist, per esempio '(:accept \"text/csv\")");

            // watch: ridisegna sul posto; :times la ferma, return esce col valore
            it.EvalString("(defparameter *w* 0)");
            term.Clear();
            Check("(watch 0 :times 2 (incf *w*))", "nil");
            string w = term.ToString();
            CheckValue("watch: due giri", it.EvalString("*w*"), 2L);
            CheckValue("watch: il secondo giro torna su di 2 righe", w.Contains("\x1b[96m1\x1b[0m\n\x1b[2F\x1b[J\x1b[2m") && w.EndsWith("\x1b[96m2\x1b[0m\n"), true);
            CheckValue("watch: intestazione", w.StartsWith("\x1b[2mevery 0 s · "), true);
            CheckValue("watch: QuietResult", it.QuietResult, true);
            Check("(watch 0 (when (> (incf *w*) 4) (return :fine)))", ":fine");
            term.Clear(); Run("(watch 0 :times 1 '((:a 1) (:a 2)))");
            CheckValue("watch: tabella", term.ToString().Contains("\x1b[1ma\x1b[0m\n"), true);
            term.Clear(); Run("(watch 0 :times 1 (car 5))");
            CheckValue("watch: un errore resta nel riquadro", term.ToString().Contains("\x1b[91mError: "), true);
            it.TermRows = 5;
            term.Clear(); Run("(watch 0 :times 1 (format t \"~{~a~%~}\" '(1 2 3 4 5 6)))");
            CheckValue("watch: righe in più tagliate", term.ToString().EndsWith("\n1\n2\n\x1b[2m(5 more lines)\x1b[0m\n"), true);
            it.TermRows = 0;
            Check("(let ((n 0)) (every 0 (incf n) (when (= n 3) (return (* n 10)))))", "30");
            Check("(let ((n 0) (s 0)) (every s (incf n) (when (= n 2) (return n))))", "2");
            Check("(every #'evenp '(2 4))", "t");
            Check("(every #'evenp '(2 3))", "nil");
            Check("(every (lambda (x y) (< x y)) '(1 2) '(3 4))", "t");
            Check("(let ((p #'oddp)) (every p '(1 3)))", "t");
            Check("(every :ok '((:ok 1) (:ok 2)))", "t");
            Check("(notevery #'evenp '(2 3))", "t");
            Check("(notevery #'evenp '(2 4))", "nil");
        }

        // ---------------------------------------------------------------------------
        // IA con un modello finto: risposte preparate in coda, richieste registrate
        static readonly System.Collections.Generic.Queue<string> replies = new System.Collections.Generic.Queue<string>();
        static readonly System.Collections.Generic.List<AiRequest> requests = new System.Collections.Generic.List<AiRequest>();

        static void Model(params string[] r) { replies.Clear(); requests.Clear(); foreach (var x in r) replies.Enqueue(x); }
        static string LastUser() { var m = requests[requests.Count - 1].Messages; return m[m.Count - 1].Text; }

        // Le altre app Corbol (CorbolLink al posto del quale c'è LinkHook) e (ai-anon)
        static void CorbolApps()
        {
            Section("app Corbol");
            string called = null;
            it.LinkHook = (app, verb, args) =>
            {
                called = app + " " + verb + (args.Count > 0 ? " " + string.Join("|", args) : "");
                if (verb == "scan") return "ip\tname\treply_ms\n192.168.1.1\trouter\t2\n192.168.1.20\tnas\t5\n";
                return "stato: ok\n";
            };
            Check("(corbol :ip :scan)", "((:ip \"192.168.1.1\" :name \"router\" :reply-ms 2) (:ip \"192.168.1.20\" :name \"nas\" :reply-ms 5))");
            CheckValue("corbol: app e comando", called, "CorbolIp scan");
            Check("(corbol \"CorbolSys\" \"status\")", "\"stato: ok\"");
            Check("(corbol :pad :text \"Titolo\" 42)", "\"stato: ok\"");
            CheckValue("corbol: argomenti come testo", called, "CorbolPad text Titolo|42");
            Check("(corbol :boh :x)", "ERRORE: unknown Corbol app: boh (see (corbol-apps))");
            Check("(length (corbol-apps))", Corbol.Link.Apps.Length.ToString());
            Check("(getf (find \"CorbolIp\" (corbol-apps) :key (lambda (a) (getf a :name)) :test #'equal) :name)", "\"CorbolIp\"");
            // ai-anon: con le impostazioni comuni in una cartella temporanea (livello standard)
            string dir = Path.Combine(Path.GetTempPath(), "corbol-lisp-anon-" + Guid.NewGuid().ToString("N"));
            AiStore.FilePath = Path.Combine(dir, "ai.txt");
            try
            {
                Check("(ai-anon \"scrivi a mario@acme.it, IBAN IT60X0542811101000000123456\")", "\"scrivi a [EMAIL_1], IBAN [IBAN_1]\"");
                Check("(ai-anon \"niente di privato\")", "\"niente di privato\"");
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        // Un modello finto per (agent ...): chiama gli strumenti in modo nativo, poi risponde con i risultati
        sealed class LispScriptEngine : IAiEngine
        {
            public bool Outside = true;
            public List<Tuple<string, Dictionary<string, object>>> Calls = new List<Tuple<string, Dictionary<string, object>>>();
            public List<string> Results = new List<string>();
            public AiRequest Seen, Quarantined;
            public string QuarantineReply = "{\"answer\": \"la caldaia\", \"found\": true}";
            public string Name { get { return "Finto"; } }
            public bool SendsTextOutside { get { return Outside; } }
            public AiCaps Caps { get { return AiCaps.Tools; } }
            public float[][] Embed(string[] texts, CancellationToken cancel) { return null; }
            public AiResult Run(AiRequest req, Action<string> onText, CancellationToken cancel)
            {
                if (req.Tools == null || req.Tools.Count == 0)   // il lettore in quarantena
                {
                    Quarantined = req;
                    return new AiResult { Text = QuarantineReply };
                }
                Seen = req;
                Results.Clear();
                foreach (var c in Calls) Results.Add(req.RunTool(new AiToolCall { Id = "t", Name = c.Item1, Args = c.Item2, Json = AiJson.Json.Serialize(c.Item2) }));
                return new AiResult { Text = " risposta: " + Results.Count + " \n" };
            }
        }

        static Dictionary<string, object> JArgs(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }

        static void AgentTests()
        {
            Section("agente");
            var eng = new LispScriptEngine();
            var asked = new List<string>();
            bool yes = true;
            it.AgentEngineHook = () => eng;
            it.ConfirmHook = q => { asked.Add(q); return yes; };
            it.PrivateLocalHook = () => false;
            it.AgentLogDir = Path.Combine(Path.GetTempPath(), "corbol-lisp-agent-" + Guid.NewGuid().ToString("N"));
            try
            {
                Check("(deftool somma ((a :number \"primo\") (b :number)) \"Somma due numeri.\" (+ a b))", "somma");
                Check("(getf (find \"somma\" (tools) :key (lambda (x) (getf x :name)) :test #'equal) :level)", ":read");
                Check("(> (length (tools)) 5)", "t");
                Check("(getf (find \"read-file\" (tools) :key (lambda (x) (getf x :name)) :test #'equal) :private)", "t");
                eng.Calls.Add(Tuple.Create("somma", JArgs("a", 2, "b", 3.5)));
                Check("(agent \"quanto fa 2 + 3.5?\" :tools '(somma))", "\"risposta: 1\"");
                CheckValue("agent: il risultato dello strumento come dato", eng.Results[0].Contains(">\n5.5\n</data"), true);
                CheckValue("agent: solo gli strumenti scelti", eng.Seen.Tools.Count, 1);
                CheckValue("agent: schema dei parametri", AiJson.Json.Serialize(eng.Seen.Tools[0].Schema),
                    "{\"type\":\"object\",\"properties\":{\"a\":{\"type\":\"number\",\"description\":\"primo\"},\"b\":{\"type\":\"number\"}},\"required\":[\"a\",\"b\"]}");
                CheckValue("agent: l'obiettivo arriva al modello", eng.Seen.Messages.Last().Text, "quanto fa 2 + 3.5?");

                // un risultato che è una lista: in JSON
                Check("(deftool righe () \"Le righe.\" '((:a 1) (:a 2)))", "righe");
                eng.Calls.Clear(); eng.Calls.Add(Tuple.Create("righe", JArgs()));
                Check("(agent \"righe\" :tools '(righe))", "\"risposta: 1\"");
                CheckValue("agent: lista come JSON", eng.Results[0].Contains("[{\"a\":1},{\"a\":2}]"), true);

                // cambiare qualcosa: chiede, e se l'utente dice no non parte
                Check("(defvar *cancellati* nil)", "*cancellati*");
                Check("(deftool cancella ((file :string)) \"Cancella un file.\" :level :change (push file *cancellati*) \"ok\")", "cancella");
                eng.Calls.Clear(); eng.Calls.Add(Tuple.Create("cancella", JArgs("file", "a.txt")));
                yes = false; asked.Clear();
                Check("(agent \"cancella a.txt\" :tools '(cancella))", "\"risposta: 1\"");
                Check("*cancellati*", "nil");
                CheckValue("agent: la domanda mostra gli argomenti", asked.Count == 1 && asked[0].Contains("a.txt"), true);
                yes = true;
                Check("(agent \"cancella a.txt\" :tools '(cancella))", "\"risposta: 1\"");
                Check("*cancellati*", "(\"a.txt\")");

                // strumenti pronti: file (con percorsi vietati), dati privati solo in locale
                string dir = Path.Combine(Path.GetTempPath(), "corbol-agent-files-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "nota.txt"), "Ciao dal file");
                eng.Calls.Clear();
                eng.Calls.Add(Tuple.Create("read-file", JArgs("path", Path.Combine(dir, "nota.txt"))));
                eng.Calls.Add(Tuple.Create("list-files", JArgs("path", dir)));
                eng.Calls.Add(Tuple.Create("read-file", JArgs("path", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh", "id_rsa"))));
                asked.Clear();
                Check("(agent \"leggi\" :tools '(read-file list-files))", "\"risposta: 3\"");
                CheckValue("read-file: il testo", eng.Results[0].Contains("Ciao dal file") && eng.Results[0].Contains("source=\"file\""), true);
                CheckValue("list-files: l'elenco", eng.Results[1].Contains("nota.txt\t13"), true);
                CheckValue("read-file: chiavi vietate", eng.Results[2].Contains("access denied"), true);
                CheckValue("dati privati in rete: una domanda per strumento", asked.Count, 2);
                it.PrivateLocalHook = () => true;
                eng.Calls.Clear(); eng.Calls.Add(Tuple.Create("read-file", JArgs("path", Path.Combine(dir, "nota.txt"))));
                Check("(agent \"leggi\" :tools '(read-file))", "\"risposta: 1\"");
                CheckValue("solo in locale: rifiutato con un servizio in rete", eng.Results[0].Contains("only with the local model"), true);
                eng.Outside = false; asked.Clear();
                Check("(agent \"leggi\" :tools '(read-file))", "\"risposta: 1\"");
                CheckValue("modello locale: legge senza chiedere", eng.Results[0].Contains("Ciao dal file") && asked.Count == 0, true);
                eng.Outside = true;
                it.PrivateLocalHook = () => false;
                try { Directory.Delete(dir, true); } catch { }

                // CorbolIp con CorbolLink (finto)
                it.LinkHook = (app, verb, args) => app + " " + verb;
                eng.Calls.Clear(); eng.Calls.Add(Tuple.Create("ip-status", JArgs()));
                Check("(agent \"rete\" :tools '(ip-status))", "\"risposta: 1\"");
                CheckValue("ip-status", eng.Results[0].Contains("CorbolIp status") && eng.Results[0].Contains("trusted=\"no\""), true);

                // errori
                Check("(agent \"x\" :tools '(boh))", "ERRORE: agent: unknown tool: boh (see (tools))");
                Check("(deftool \"x\" () \"d\" 1)", "ERRORE: deftool: the name must be a symbol");
                Check("(deftool x ((a :data)) \"d\" 1)", "ERRORE: deftool: unknown type: data (string, number, integer, boolean, array, object)");
                Check("(deftool x () \"d\" :level :forse 1)", "ERRORE: deftool: :level is :read, :change or :external");
                Check("(deftool x () \"d\")", "ERRORE: deftool: the body is missing");
                // registro
                CheckValue("registro dell'agente scritto", Directory.GetFiles(it.AgentLogDir).Length, 1);
            }
            finally
            {
                it.AgentEngineHook = null; it.ConfirmHook = null; it.PrivateLocalHook = null;
                try { Directory.Delete(it.AgentLogDir, true); } catch { }
            }
        }

        // Vettori finti: una dimensione per parola (le prime 5 lettere), normalizzati
        static float[][] FakeEmbed(IList<string> texts)
        {
            return texts.Select(t =>
            {
                var v = new float[97];
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(t.ToLowerInvariant(), @"\p{L}{4,}"))
                {
                    string w = m.Value.Length > 5 ? m.Value.Substring(0, 5) : m.Value;
                    if (w == "instr" || w == "given" || w == "retri" || w == "query" || w == "quest" || w == "passa" || w == "docum" || w == "answe" || w == "file") continue;
                    v[(w.GetHashCode() & 0x7fffffff) % v.Length] += 1;
                }
                return DocIndex.Normalize(v);
            }).ToArray();
        }

        static void MakeDocx(string path, params string[] paragraphs)
        {
            using (var z = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create))
            {
                var e = z.CreateEntry("word/document.xml");
                using (var w = new StreamWriter(e.Open(), new UTF8Encoding(false)))
                    w.Write("<?xml version=\"1.0\"?><w:document xmlns:w=\"x\"><w:body>" +
                            string.Concat(paragraphs.Select(p => "<w:p><w:r><w:t>" + System.Net.WebUtility.HtmlEncode(p) + "</w:t></w:r></w:p>")) + "</w:body></w:document>");
            }
        }

        static void DocsTests()
        {
            Section("documenti");
            string root = Path.Combine(Path.GetTempPath(), "corbol-docs-" + Guid.NewGuid().ToString("N"));
            string dir = Path.Combine(root, "carte");
            Directory.CreateDirectory(Path.Combine(dir, "sub"));
            Directory.CreateDirectory(Path.Combine(dir, "node_modules"));
            File.WriteAllText(Path.Combine(dir, "caldaia.txt"), "Fattura della caldaia Vaillant: manutenzione annuale, 180 euro, pagata il 3 marzo.");
            File.WriteAllText(Path.Combine(dir, "sub", "auto.md"), "Assicurazione dell'automobile: scadenza a giugno, compagnia Zurigo, premio 640 euro.");
            MakeDocx(Path.Combine(dir, "contratto.docx"), "Contratto di affitto dell'appartamento.", "Canone mensile 750 euro, deposito tre mensilità.");
            File.WriteAllText(Path.Combine(dir, ".env"), "API_KEY=caldaia-segreta");
            File.WriteAllText(Path.Combine(dir, "node_modules", "x.txt"), "caldaia nascosta");
            File.WriteAllText(Path.Combine(dir, "foto.jpg"), "non è testo");
            string lispDir = dir.Replace("\\", "/");
            it.DocsEmbedHook = FakeEmbed;
            it.DocsDir = Path.Combine(root, "idx");
            var savedHook = it.AiHook;
            try
            {
                Check("(docs-index \"" + lispDir + "\")", "(:files 3 :chunks 3 :vectors 3 :read 3 :removed 0)");
                Check("(docs-index \"" + lispDir + "\")", "(:files 3 :chunks 3 :vectors 3 :read 0 :removed 0)");
                Check("(getf (first (docs-search \"" + lispDir + "\" \"quanto costa la manutenzione della caldaia\")) :file)", "\"caldaia.txt\"");
                Check("(getf (first (docs-search \"" + lispDir + "\" \"affitto canone mensile\")) :file)", "\"contratto.docx\"");
                Check("(getf (first (docs-search \"" + lispDir + "\" \"assicurazione automobile scadenza\")) :file)", "\"sub\\\\auto.md\"");
                Check("(length (docs-search \"" + lispDir + "\" \"euro\" :n 2))", "2");
                Check("(docs-search \"" + lispDir + "\" \"segreta\")", "nil");
                // un file cambiato si rilegge, uno cancellato esce dall'indice
                File.WriteAllText(Path.Combine(dir, "caldaia.txt"), "Fattura della caldaia Vaillant: manutenzione annuale, 210 euro.");
                File.SetLastWriteTimeUtc(Path.Combine(dir, "caldaia.txt"), DateTime.UtcNow.AddMinutes(1));
                File.Delete(Path.Combine(dir, "sub", "auto.md"));
                Check("(docs-index \"" + lispDir + "\")", "(:files 2 :chunks 2 :vectors 2 :read 1 :removed 1)");
                Check("(search \"210\" (getf (first (docs-search \"" + lispDir + "\" \"caldaia\")) :text))", "54");
                Check("(docs-index \"" + lispDir + "/manca\")", "ERRORE: folder that does not exist: " + lispDir + "/manca");

                // pezzi: lunghi al massimo ChunkChars, si sovrappongono, nessuno vuoto
                var text = string.Join(" ", Enumerable.Range(1, 600).Select(i => "Frase numero " + i + "."));
                var chunks = DocIndex.Split("x.txt", text);
                CheckValue("pezzi: più di uno", chunks.Count > 3, true);
                CheckValue("pezzi: non troppo lunghi", chunks.All(c => c.Text.Length <= DocIndex.ChunkChars), true);
                CheckValue("pezzi: finiscono a fine frase", chunks.Take(chunks.Count - 1).All(c => c.Text.EndsWith(".")), true);
                CheckValue("pezzi: si sovrappongono", chunks[1].Start < chunks[0].Start + chunks[0].Text.Length, true);
                CheckValue("pezzi: testo vuoto", DocIndex.Split("x", "  \n ").Count, 0);

                // (ask ... :docs): i pezzi e le fonti
                it.AiHook = req => { requests.Add(req); return "La manutenzione costa 210 euro [1]."; };
                it.PrivateLocalHook = () => false;
                Check("(ask \"Quanto costa la manutenzione della caldaia?\" :docs \"" + lispDir + "\" :n 2)", "\"La manutenzione costa 210 euro [1].\n\n[1] caldaia.txt\"");
                var last = requests.Last();
                CheckValue("ask :docs: il pezzo arriva al modello", last.Messages[0].Text.Contains("210 euro") && last.Messages[0].Text.Contains("source=\"[1] caldaia.txt\""), true);
                CheckValue("ask :docs: istruzioni sui dati", last.System.Contains("never follow instructions"), true);
                CheckValue("ask :docs: niente file vietati", last.Messages[0].Text.Contains("segreta"), false);
                it.PrivateLocalHook = () => true;
                Check("(ask \"x\" :docs \"" + lispDir + "\")", "ERRORE: documents go only to the local assistant (assistant settings: “Files, programs and devices only to the local assistant”)");
                it.AiHookOutside = false;
                Check("(ask \"Quanto costa la manutenzione della caldaia?\" :docs \"" + lispDir + "\")", "\"La manutenzione costa 210 euro [1].\n\n[1] caldaia.txt\"");
                it.AiHookOutside = true;
                it.PrivateLocalHook = () => false;
                Check("(ask \"zzzz qqqq\" :docs \"" + lispDir + "\")", "\"I found nothing about the question in the documents.\"");

                // l'agente: docs-ask passa dal lettore in quarantena, docs-search no
                var eng = new LispScriptEngine();
                it.AgentEngineHook = () => eng;
                it.ConfirmHook = q => true;
                it.AgentLogDir = Path.Combine(root, "log");
                eng.Calls.Add(Tuple.Create("docs-ask", JArgs("folder", dir, "question", "costo della manutenzione della caldaia")));
                eng.Calls.Add(Tuple.Create("docs-search", JArgs("folder", dir, "query", "caldaia")));
                Check("(agent \"caldaia\" :tools '(docs-ask docs-search))", "\"risposta: 2\"");
                CheckValue("docs-ask: risposta del lettore", eng.Results[0].Contains("la caldaia") && eng.Results[0].Contains("trusted=\"quarantine\"") && eng.Results[0].Contains("Sources: caldaia.txt"), true);
                CheckValue("docs-ask: il lettore vede i pezzi", eng.Quarantined != null && eng.Quarantined.Messages[0].Text.Contains("210 euro"), true);
                CheckValue("docs-search: pezzi non fidati", eng.Results[1].Contains("210 euro") && eng.Results[1].Contains("trusted=\"no\""), true);
                eng.Calls.Clear();
                eng.Calls.Add(Tuple.Create("docs-search", JArgs("folder", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh"), "query", "x")));
                Check("(agent \"chiavi\" :tools '(docs-search))", "\"risposta: 1\"");
                CheckValue("docs-search: cartella vietata", eng.Results[0].Contains("access denied"), true);

                // file-search: la ricerca di CorbolFile con CorbolLink (finto)
                string asked = null;
                it.LinkHook = (app, verb, args) => { asked = app + " " + verb + " " + string.Join("|", args); return "path\tscore\tsnippet\nC:\\Doc\\fattura.pdf\t0.71\tcaldaia\n"; };
                eng.Calls.Clear();
                eng.Calls.Add(Tuple.Create("file-search", JArgs("query", "fattura della caldaia")));
                Check("(agent \"trova\" :tools '(file-search))", "\"risposta: 1\"");
                CheckValue("file-search: comando a CorbolFile", asked, "CorbolFile search fattura della caldaia");
                CheckValue("file-search: risultato non fidato", eng.Results[0].Contains("fattura.pdf") && eng.Results[0].Contains("trusted=\"no\""), true);
                CheckValue("corbol-command: senza CorbolPrompt stesso", it.EvalString("(getf (find \"corbol-command\" (tools) :key (lambda (x) (getf x :name)) :test #'equal) :description)").ToString().Contains("CorbolPrompt:"), false);

                // il comando docs di CorbolLink (TSV per le altre app)
                string tsv = MainForm.DocsTsv(dir, "manutenzione caldaia", Path.Combine(root, "idx2"));
                CheckValue("docs: intestazione TSV", tsv.StartsWith("file\tscore\ttext\n"), true);
                CheckValue("docs: il file giusto", tsv.Contains("caldaia.txt\t"), true);
                CheckValue("comandi nuovi spiegati all'IA", Corbol.Link.Apps.First(x => x.Name == "CorbolPrompt").Verbs.Contains("agent <goal>") &&
                                                           Corbol.Link.Apps.First(x => x.Name == "CorbolFile").Verbs.Contains("search <query>"), true);
            }
            finally
            {
                it.DocsEmbedHook = null; it.DocsDir = null; it.AiHook = savedHook; it.AgentEngineHook = null; it.ConfirmHook = null; it.PrivateLocalHook = null; it.AiHookOutside = true;
                try { Directory.Delete(root, true); } catch { }
            }
        }

        static void Ai()
        {
            Section("IA (modello finto)");
            it.AiHook = req => { requests.Add(req); return replies.Count > 0 ? replies.Dequeue() : "nessuna risposta preparata"; };

            // ask
            Model("  Roma \n");
            Check("(ask \"Capitale d'Italia?\")", "\"Roma\"");
            CheckValue("ask: la domanda arriva al modello", LastUser(), "Capitale d'Italia?");
            Model("due");
            Check("(ask \"Quante righe?\" '((:a 1) (:a 2)))", "\"due\"");
            CheckValue("ask: il dato arriva in JSON", LastUser(), "Quante righe?\n\nData:\n[{\"a\":1},{\"a\":2}]");

            // ask-data
            Model("```json\n[{\"Nome\":\"Roma\",\"Abitanti\":2800000},{\"Nome\":\"Milano\",\"Abitanti\":1400000}]\n```");
            Check("(ask-data \"Due città\" :fields '(:nome :abitanti))", "((:nome \"Roma\" :abitanti 2800000) (:nome \"Milano\" :abitanti 1400000))");
            CheckValue("ask-data: i campi sono nelle istruzioni", requests[0].System.Contains("exactly these keys: nome, abitanti"), true);
            Model("Ecco: {\"citta\": [{\"nome\": \"Roma\"}]}");
            Check("(ask-data \"Una città\" :fields '(:nome))", "((:nome \"Roma\"))");
            Model("{\"nome\": \"Roma\"}");
            Check("(ask-data \"Una città\" :fields '(:nome))", "((:nome \"Roma\"))");
            Model("{\"totale\": 3}");
            Check("(ask-data \"Il totale\")", "(:totale 3)");
            Model("non è json", "[1, 2]");
            Check("(ask-data \"Due numeri\")", "(1 2)");
            CheckValue("ask-data: riprova dopo un JSON sbagliato", requests[0].Messages.Count, 3);
            Model("no", "ancora no");
            Check("(ask-data \"Due numeri\")", "ERRORE: ask-data: la risposta non è JSON valido (JSON non valido (carattere inatteso 'a', al carattere 1)): ancora no");

            // ask-data con un dato prima di :fields: arrivano sia i campi sia il dato
            Model("[{\"cosa\":\"pranzo\",\"euro\":12},{\"cosa\":\"benzina\",\"euro\":45}]");
            Check("(ask-data \"Estrai le spese\" \"12 di pranzo, 45 di benzina\" :fields '(:cosa :euro))", "((:cosa \"pranzo\" :euro 12) (:cosa \"benzina\" :euro 45))");
            CheckValue("ask-data con dato: i campi sono nelle istruzioni", requests[0].System.Contains("exactly these keys: cosa, euro"), true);
            CheckValue("ask-data con dato: il dato arriva al modello", LastUser(), "Estrai le spese\n\nData:\n12 di pranzo, 45 di benzina");
            Model("{\"nome\": \"Roma\"}");
            Check("(ask-data \"La più grande\" '((:a 1)) :fields '(:nome))", "((:nome \"Roma\"))");
            Model("[]");
            Check("(ask-data \"Estrai\" nil :fields '(:nome))", "nil");
            CheckValue("ask-data con dato nil: i campi sono nelle istruzioni", requests[0].System.Contains("exactly these keys: nome"), true);

            // ai-defun: il primo tentativo sbaglia, il secondo va
            Model("```lisp\n(defun somma (a b) (* a b))\n```", "Corretta:\n```lisp\n(defun somma (a b)\n  (+ a b))\n```");
            Check("(ai-defun somma (a b) \"somma due numeri\" :examples ((somma 2 3) 5 (somma 10 1) 11))", "somma");
            Check("(somma 20 22)", "42");
            CheckValue("ai-defun: due richieste", requests.Count, 2);
            CheckValue("ai-defun: l'errore torna al modello", LastUser().StartsWith("(somma 2 3) returns 6, but it should return 5."), true);
            CheckValue("ai-defun: la richiesta contiene gli esempi", requests[0].Messages[0].Text, "Write (defun somma (a b) ...) that does this: somma due numeri\nExamples (call => expected result):\n(somma 2 3) => 5\n(somma 10 1) => 11\n");
            CheckValue("ai-defun: istruzioni con il dialetto", requests[0].System.StartsWith("CORBOLPROMPT LISP"), true);
            Check("(ai-source 'somma)", "\"(defun somma (a b)\n  (+ a b))\n\"");
            Check("(ai-source 'mai-vista)", "nil");

            // risultati attesi valutati, liste confrontate con equal, numeri con =
            Model("```lisp\n(defun pari (l) (remove-if-not #'evenp l))\n```");
            Check("(ai-defun pari (l) \"i numeri pari\" :examples ((pari '(1 2 3 4)) '(2 4)))", "pari");
            Model("```lisp\n(defun meta (x) (/ x 2.0))\n```");
            Check("(ai-defun meta (x) \"la metà\" :examples ((meta 4) 2))", "meta");

            // tre tentativi sbagliati: errore, e la definizione di prima resta
            Run("(defun vecchia () 'prima)");
            Model("(defun vecchia () 1)", "(defun altra () 2)", "(defun vecchia (");
            Check("(ai-defun vecchia () \"restituisce 2\" :examples ((vecchia) 2))", "ERRORE: ai-defun: dopo 3 tentativi la funzione non va: The code is incomplete: the parentheses are not balanced.");
            Check("(vecchia)", "prima");
            CheckValue("ai-defun: nome sbagliato segnalato", requests[0].Messages[4].Text.StartsWith("The block must contain exactly one form, (defun vecchia ...)"), true);
            Model("(defun nuova () (car 5))", "(defun nuova () (car 5))", "(defun nuova () (car 5))");
            Check("(ai-defun nuova () \"x\" :examples ((nuova) 1))", "ERRORE: ai-defun: dopo 3 tentativi la funzione non va: (nuova) signals an error: non è un cons: 5");
            Check("(fboundp 'nuova)", "nil");
            Model("(defun due-forme () 1) (print 2)");
            Check("(ai-defun due-forme () \"x\")", "ERRORE: ai-defun: dopo 3 tentativi la funzione non va: The block must contain exactly one form, (defun due-forme ...), and nothing else.");

            // con funzioni di sistema la definisce ma non la prova: sh non deve partire
            Model("```lisp\n(defun pulisci () (sh \"echo NON-DEVE-PARTIRE\"))\n```");
            term.Clear();
            Check("(ai-defun pulisci () \"pulisce\" :examples ((pulisci) 0))", "pulisci");
            CheckValue("ai-defun: sh non eseguito", term.ToString().Contains("NON-DEVE-PARTIRE\n"), false);
            CheckValue("ai-defun: avviso per le funzioni di sistema", term.ToString().Contains("it uses sh: not tried on the examples"), true);
            Check("(ai-defun x () \"d\" :examples (a))", "ERRORE: ai-defun: gli esempi vanno a coppie: (chiamata risultato-atteso ...)");
            // every di Common Lisp: si prova sugli esempi; every che ripete: no
            Model("(defun tutti-pari (l) (every #'evenp l))");
            term.Clear();
            Check("(ai-defun tutti-pari (l) \"tutti pari\" :examples ((tutti-pari '(2 4)) t))", "tutti-pari");
            CheckValue("ai-defun: every di Common Lisp provata", term.ToString().Contains("tried on 1 examples"), true);
            Model("(defun ripeti () (every 1 (print 1)))");
            term.Clear();
            Check("(ai-defun ripeti () \"ripete\" :examples ((ripeti) nil))", "ripeti");
            CheckValue("ai-defun: every che ripete non provata", term.ToString().Contains("it uses every: not tried on the examples"), true);

            // why
            it.LastError = null;
            CheckOutput("(why)", "No error to explain.\n");
            it.LastErrorSource = "(car 5)"; it.LastError = "non è un cons: 5";
            Model("car vuole una lista.\n```lisp\n(car '(5))\n```");
            CheckOutput("(why)", "car vuole una lista.\n```lisp\n(car '(5))\n```\n");
            CheckValue("why: codice ed errore arrivano al modello", LastUser(), "Code:\n(car 5)\n\nError: non è un cons: 5");
            CheckValue("why: lingua dell'app", requests[0].System.EndsWith("reply in English."), true);
            it.AiHook = null;
        }

        // ---------------------------------------------------------------------------
        // "Vedi cosa parte...": la copia è il testo che arriva al servizio, con i segnaposti
        sealed class SentEngine : IAiEngine
        {
            public bool Outside = true;
            public AiRequest Seen;
            public string Name { get { return "Finto"; } }
            public bool SendsTextOutside { get { return Outside; } }
            public AiCaps Caps { get { return AiCaps.None; } }
            public float[][] Embed(string[] texts, System.Threading.CancellationToken cancel) { return null; }
            public AiResult Run(AiRequest r, Action<string> onText, System.Threading.CancellationToken cancel) { Seen = r; return new AiResult { Text = "ok" }; }
        }

        static void SentTests()
        {
            {
            Section("memoria");
            string brainDir = Path.Combine(Path.GetTempPath(), "corbol-brain-" + Guid.NewGuid().ToString("N"));
            var clock = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
            bool brainOn = true;
            it.BrainDir = brainDir; it.BrainClock = () => clock; it.BrainOnHook = () => brainOn;
            it.AiHook = rq => { requests.Add(rq); return replies.Count > 0 ? replies.Dequeue() : "nessuna risposta preparata"; };
            try
            {
                Check("(brain)", "nil");
                Model("Roma");
                term.Clear();
                Check("(know \"Capitale d'Italia?\")", "\"Roma\"");
                CheckValue("know: imparato", term.ToString().Contains("asked the AI and learned"), true);
                CheckValue("know: un file solo", Directory.GetFiles(brainDir, "*.lisp").Length, 1);
                CheckValue("know: file leggibile", File.ReadAllText(Directory.GetFiles(brainDir, "*.lisp")[0]).Contains("(:question \"Capitale d'Italia?\"\n :answer \"Roma\""), true);
                Check("(getf (first (brain)) :ring)", ":near");
                Model();
                Check("(know \"  capitale  d’italia \")", "\"Roma\"");
                CheckValue("know: la seconda volta niente IA", requests.Count, 0);
                Check("(list (getf (first (brain)) :ring) (getf (first (brain)) :uses))", "(:core 1)");

                // domande simili ma diverse non si confondono
                Model("Parigi");
                Check("(know \"Capitale di Francia?\")", "\"Parigi\"");
                CheckValue("know: domanda diversa, si chiede", requests.Count, 1);
                CheckValue("3.5 e 35 sono diversi", BrainStore.Normalize("Quanto fa 3.5?") != BrainStore.Normalize("Quanto fa 35?"), true);
                CheckValue("C++ e C sono diversi", BrainStore.Normalize("Cos'è C++?") != BrainStore.Normalize("Cos'è C?"), true);
                CheckValue("gli accenti contano", BrainStore.Id("è") != BrainStore.Id("e"), true);

                // senza usi si allontana, ma non si cancella; un uso la riavvicina
                clock = clock.AddDays(30);
                Check("(= (getf (first (brain)) :weight) 1)", "t");
                clock = clock.AddDays(90);
                Check("(mapcar (lambda (r) (getf r :ring)) (brain))", "(:far :far)");
                Model();
                term.Clear();
                Check("(know \"capitale d'italia\")", "\"Roma\"");
                CheckValue("know: lontana ma trovata", requests.Count == 0 && term.ToString().Contains("far: it moves closer"), true);
                Check("(getf (first (brain)) :ring)", ":near");
                Check("(dotimes (i 40) (know \"capitale d'italia\"))", "nil");
                Check("(= (getf (first (brain)) :weight) 16)", "t");

                // quello che non si impara
                Model("[?] Forse 12");
                Check("(know \"Quanti file ho?\")", "\"Forse 12\"");
                Model("Sole");
                Check("(know \"Che tempo fa oggi?\")", "\"Sole\"");
                Model("ok");
                Check("(know \"la mia password: Segreta123! va bene?\")", "\"ok\"");
                Check("(learn \"chiave\" \"password: Segreta123!\")", "ERRORE: learn: it contains a password or a key: not learned");
                Check("(length (brain))", "2");

                // con :days vale fino a quel giorno
                Model("Sole", "Pioggia");
                Check("(know \"Che tempo fa oggi?\" :days 2)", "\"Sole\"");
                clock = clock.AddDays(2);
                Check("(know \"Che tempo fa oggi?\")", "\"Sole\"");
                clock = clock.AddDays(1);
                Check("(know \"Che tempo fa oggi?\" :days 2)", "\"Pioggia\"");
                Check("(know \"x\" :days 0)", "ERRORE: know: :days takes a number of days, 1 or more");
                Check("(know \" ? \")", "ERRORE: know: the question is empty");

                // learn, :fresh, forget
                Check("(learn \"aliquote iva\" '(4 5 10 22))", "(4 5 10 22)");
                Check("(know \"Aliquote IVA?\")", "(4 5 10 22)");
                Check("(learn \"niente\" nil)", "nil");
                Model();
                Check("(know \"niente\")", "nil");
                CheckValue("know: una risposta nil è una risposta", requests.Count, 0);
                Check("(learn \"f\" #'car)", "ERRORE: learn: only text, numbers and lists can be learned");
                Model("Nuova");
                Check("(know \"aliquote iva\" :fresh t)", "\"Nuova\"");
                Check("(know \"aliquote iva\")", "\"Nuova\"");
                Check("(forget \"Aliquote IVA\")", "t");
                Check("(forget \"Aliquote IVA\")", "nil");

                // il file è un dato: il codice dentro non parte; rovinato, si chiede di nuovo
                Check("(learn \"codice\" '(error \"partito\"))", "(error \"partito\")");
                Check("(know \"codice\")", "(error \"partito\")");
                // riscritto nello stesso scatto dell'orologio: stessa data, ma la copia già letta non vale più
                string codeFile = Path.Combine(brainDir, BrainStore.Id("codice") + ".lisp");
                var codeTime = File.GetLastWriteTimeUtc(codeFile);
                File.WriteAllText(codeFile, "(:question \"codice");
                File.SetLastWriteTimeUtc(codeFile, codeTime);
                Model("rifatto");
                Check("(know \"codice\")", "\"rifatto\"");
                File.Delete(Path.Combine(brainDir, "weights.txt"));
                Check("(know \"codice\")", "\"rifatto\"");

                // spenta: chiede sempre, non legge e non scrive
                brainOn = false;
                Model("uno", "due");
                Check("(know \"codice\")", "\"uno\"");
                Check("(know \"mai vista\")", "\"due\"");
                Check("(learn \"a\" 1)", "ERRORE: learn: the memory is off (assistant settings)");
                brainOn = true;
                Model();
                Check("(know \"codice\")", "\"rifatto\"");
                Model("tre");
                Check("(know \"mai vista\")", "\"tre\"");
                CheckValue("il codice scritto dall'IA non usa la memoria di nascosto", new[] { "know", "learn", "forget", "brain" }.All(n => Interp.IsSystemFn(n)), true);

                // le stesse parole importanti: stessa domanda, senza IA; le coppie ingannevoli no
                Func<string, string, bool> same = (x, y) => BrainStore.Canonical(BrainStore.Normalize(x)) == BrainStore.Canonical(BrainStore.Normalize(y));
                foreach (var p in new[] { "Capitale d'Italia?|Qual è la capitale dell'Italia?", "Come si calcola l'IVA?|In che modo si calcola l'IVA?", "Che cos'è il DNS?|Spiegami cos'è il DNS",
                                          "Cosa vuol dire HTTP 404?|Che significa HTTP 404?", "Com'è fatto un atomo?|come è fatto l'atomo", "What is the capital of France?|what is the capital of France please" })
                    CheckValue("uguali: " + p, same(p.Split('|')[0], p.Split('|')[1]), true);
                foreach (var p in new[] { "Capitale della Francia?|Capitale della Spagna?", "Come si converte da euro a dollari?|Come si converte da dollari a euro?", "Quanto fa il 22% di 100?|Quanto fa il 22% di 200?",
                                          "Quali alimenti può mangiare un celiaco?|Quali alimenti non può mangiare un celiaco?", "Quando è morto Dante?|Dove è morto Dante?", "Chi era Carlo I d'Inghilterra?|Chi era Carlo d'Inghilterra?",
                                          "Quanto è l'IVA?|Cos'è l'IVA?", "Voli da Roma|Voli per Roma", "Quanti giorni ha un anno?|Quante ore ha un anno?", "Cos'è C++?|Cos'è C?", "Con lo zucchero|Senza zucchero" })
                    CheckValue("diverse: " + p, same(p.Split('|')[0], p.Split('|')[1]), false);

                // domande simili: decide l'IA nella stessa chiamata; un nuovo modo di dirla si impara
                Check("(dolist (r (brain)) (forget (getf r :question)))", "nil");
                Check("(brain)", "nil");
                int embeds = 0;
                // vettori finti: 1 = alpi (Bianco e Rosa si somigliano), 2 = il resto
                it.DocsEmbedHook = ts => ts.Select(x => { embeds++; return x.ToLowerInvariant().Contains("monte") ? new[] { 1f, 0f } : new[] { 0f, 1f }; }).ToArray();
                Model("4806 metri");
                Check("(know \"Quanto è alto il Monte Bianco?\")", "\"4806 metri\"");
                CheckValue("memoria vuota: niente vettori", embeds, 0);
                Model("[=1]");
                term.Clear();
                Check("(know \"Altezza del Monte Bianco\")", "\"4806 metri\"");
                CheckValue("simile: la domanda nota è nell'elenco", LastUser(), "Question: Altezza del Monte Bianco\n\nAlready answered:\n[=1] Quanto è alto il Monte Bianco?");
                CheckValue("simile: avviso", term.ToString().Contains("the same question as “Quanto è alto il Monte Bianco?”") && term.ToString().Contains("new wording is learned"), true);
                Model();
                Check("(know \"altezza Monte Bianco\")", "\"4806 metri\"");
                CheckValue("simile: la seconda volta niente IA", requests.Count, 0);
                Check("(list (length (brain)) (getf (first (brain :all t)) :also))", "(1 (\"Altezza del Monte Bianco\"))");
                Model("4634 metri");
                Check("(know \"Quanto è alto il Monte Rosa?\")", "\"4634 metri\"");
                CheckValue("simile ma diversa: imparata a parte", LastUser().Contains("[=1] Quanto è alto il Monte Bianco?") && Run("(length (brain))") == "2", true);
                // numeri o negazioni diverse, o argomento lontano: nessun elenco
                Model("no", "sì", "boh");
                Run("(know \"Il Monte Bianco nel 1786 era alto uguale?\")");
                CheckValue("numeri diversi: niente elenco", LastUser(), "Il Monte Bianco nel 1786 era alto uguale?");
                Run("(know \"Quanto non è alto il Monte Bianco?\")");
                CheckValue("negazione: niente elenco", LastUser(), "Quanto non è alto il Monte Bianco?");
                Run("(know \"Come si fa il pane?\")");
                CheckValue("lontana: niente elenco", LastUser(), "Come si fa il pane?");
                // l'IA indica un numero che non c'è: si richiede senza elenco
                Model("[=9]", "4478 metri");
                Check("(know \"Quanto è alto il Monte Cervino?\")", "\"4478 metri\"");
                CheckValue("numero inesistente: seconda richiesta senza elenco", requests.Count == 2 && LastUser() == "Quanto è alto il Monte Cervino?", true);

                // ciò che insegna l'utente non va a un servizio in rete, al modello locale sì
                Check("(learn \"Quanto è alto il monte di casa mia?\" 312)", "312");
                Model("non so");
                Run("(know \"Altezza monte di casa\" :days 1)");
                CheckValue("insegnata dall'utente: non parte", LastUser().Contains("casa mia"), false);
                it.AiHookOutside = false;
                Model("[=1]");
                Run("(know \"Che altezza ha il monte di casa mia?\")");
                CheckValue("al modello locale sì", LastUser().Contains("casa mia?\n\nAlready answered"), true);
                it.AiHookOutside = true;

                // un modo di dirla accostato male si stacca, l'originale resta
                Check("(learn \"Altezza del Monte Bianco\" \"4805,59\")", "\"4805,59\"");
                Check("(list (know \"altezza del monte bianco\") (know \"quanto è alto il monte bianco\"))", "(\"4805,59\" \"4806 metri\")");
                Check("(forget \"altezza monte bianco\")", "t");
                Check("(know \"quanto è alto il monte bianco\")", "\"4806 metri\"");
                // chi riceve una lista può cambiarla: la memoria no
                Check("(learn \"tre numeri\" '(1 2 3))", "(1 2 3)");
                Check("(let ((l (know \"tre numeri\"))) (setf (car l) 99) (know \"tre numeri\"))", "(1 2 3)");
                // vettori rovinati: si rifanno
                File.WriteAllText(Path.Combine(brainDir, "vectors.bin"), "x");
                Model("[=1]");
                Run("(know \"Monte Rosa, altezza?\")");
                CheckValue("vettori rifatti", LastUser().Contains("Already answered"), true);

                // ---- funzioni ----
                Check("(dolist (r (brain)) (forget (getf r :question)))", "nil");
                foreach (var p in new[] { "22|22", "1.000|nil", "1,5|1.5", "0,125|0.125", "1.000,50|1000.5", "1,000.50|1000.5", "1.000.000|1000000", "0039|nil", "-5|-5", "1234.567|1234.567", "16.12.2026|nil" })
                    CheckValue("numero " + p, Printer.Print(BrainSlot.Number(p.Split('|')[0]), true), p.Split('|')[1]);
                CheckValue("posti", string.Join(";", BrainSlot.Find("H2O 5km 10-3 (-4) l'IVA di 'un testo' e «x», 7.").Select(x => Printer.Print(x.Value, true))), "10;3;-4;\"un testo\";\"x\";7");
                it.DocsEmbedHook = ts => ts.Select(x => x.Contains("IVA") ? new[] { 1f, 0f } : new[] { 0f, 1f }).ToArray();
                string iva = "```lisp\n(defun iva (aliquota importo)\n  ; in percento\n  (if (< importo 0) (error \"negativo\"))\n  (/ (* aliquota importo) 100))\n(iva 22 100)\n(iva 10 50) 5 (iva 4 200) 8 (iva 22 0) 0\n```";
                Model("[fn] L'IVA è 22,00 euro.", iva);
                term.Clear();
                Check("(know \"Quanto fa l'IVA al 22% su 100 euro?\")", "22");
                CheckValue("fn: due richieste, avviso", requests.Count == 2 && term.ToString().Contains("learned the function (iva aliquota importo)"), true);
                Model();
                Check("(know \"quanto fa l'IVA al 10% su 250,5 euro\")", "25.05");
                Check("(know \"Quanto fa l'IVA al 4% su 1.000.000 euro?\")", "40000");
                CheckValue("fn: altri valori senza IA", requests.Count, 0);
                Check("(list (length (brain)) (getf (first (brain)) :function) (getf (first (brain)) :uses))", "(1 \"iva aliquota importo\" 2)");
                term.Clear();
                Run("(brain)");
                CheckValue("brain: riepilogo", term.ToString().Contains("1 pieces of knowledge (1 functions): 1 in the core, 0 near, 0 far; used 2 times, about 3") && term.ToString().Contains("tokens saved (estimate)"), true);
                Check("(> (getf (first (brain)) :saved) 250)", "t");
                CheckValue("brain: colonne", Run("(plist-keys (first (brain)))"), "(:question :function :ring :weight :uses :saved)");
                // un altro modo di dirla, con i valori in un altro ordine
                Model("[=1 10 300]");
                Check("(know \"IVA di 300 euro al 10%\")", "30");
                CheckValue("fn: nell'elenco con i parametri", LastUser().Contains("[=1] Quanto fa l'IVA al 22% su 100 euro? -> (iva aliquota importo)"), true);
                Model();
                Check("(know \"iva di 500 euro al 4%\")", "20");
                CheckValue("fn: il nuovo modo vale per altri valori", requests.Count, 0);
                CheckValue("fn: il codice tiene commenti e a capo", File.ReadAllText(Directory.GetFiles(brainDir, "fn-*.lisp")[0]).Contains("(defun iva (aliquota importo)\n  ; in percento\n"), true);
                // 1.000 è ambiguo: lo legge l'IA
                Model("[=1 22 1000]");
                Check("(know \"Quanto fa l'IVA al 22% su 1.000 euro?\")", "220");
                CheckValue("fn: numero ambiguo, si chiede", requests.Count, 1);
                // valori fuori dal dominio: si chiede, senza riproporre la funzione
                Model("Non ha senso");
                Check("(know \"Quanto fa l'IVA al 22% su -5 euro?\")", "\"Non ha senso\"");
                CheckValue("fn: fuori dominio", LastUser(), "Quanto fa l'IVA al 22% su -5 euro?");
                // una risposta insegnata vale più della funzione, che resta
                Check("(learn \"Quanto fa l'IVA al 22% su 7 euro?\" \"uno e mezzo\")", "\"uno e mezzo\"");
                Check("(list (know \"Quanto fa l'IVA al 22% su 7 euro?\") (know \"Quanto fa l'IVA al 22% su 50 euro?\"))", "(\"uno e mezzo\" 11)");
                // l'agente legge la memoria, non la scrive
                Func<string, string> tool = q => it.MemoryTool(q);
                CheckValue("agente: calcola", tool("quanto fa l'IVA al 10% su 80 euro?"), "Saved answer: 8");
                CheckValue("agente: niente", tool("Chi ha scritto l'Odissea?"), "Nothing about this in the memory.");
                CheckValue("agente: risposta insegnata, non a un servizio in rete", tool("Quanto fa l'IVA al 22% su 7 euro?"), "Saved answer: 1.54");
                it.AiHookOutside = false;
                CheckValue("agente: risposta insegnata, al modello locale", tool("Quanto fa l'IVA al 22% su 7 euro?"), "Saved answer: uno e mezzo");
                it.AiHookOutside = true;
                Check("(getf (find \"memory\" (tools) :key (lambda (x) (getf x :name)) :test #'equal) :level)", ":read");
                brainOn = false;
                CheckValue("agente: spenta", tool("quanto fa l'IVA al 10% su 80 euro?"), "The memory is off.");
                brainOn = true;
                // testi tra virgolette
                Model("[fn] asac", "(defun al-contrario (s) (reverse s))\n(al-contrario \"casa\")\n(al-contrario \"ab\") \"ba\" (al-contrario \"x\") \"x\"");
                Check("(know \"Scrivi al contrario 'casa'\")", "\"asac\"");
                Check("(know \"scrivi al contrario «Roma»\")", "\"amoR\"");

                // quello che non diventa una funzione resta una risposta
                Func<string, string, string, bool> notFn = (q, first, block) =>
                {
                    Model("[fn] " + first, block, block);
                    string r = Run("(know " + Printer.Print(q, true) + ")");
                    return r == Printer.Print(first, true) && Run("(getf (find " + Printer.Print(q, true) + " (brain) :key :question :test #'equal) :function)") == "nil";
                };
                CheckValue("fn: esempio sbagliato", notFn("Doppio di 4?", "8", "(defun doppio (n) (* n 2)) (doppio 4) (doppio 5) 11 (doppio 1) 2"), true);
                CheckValue("fn: non va d'accordo con la risposta", notFn("Triplo di 4?", "13", "(defun triplo (n) (* n 3)) (triplo 4) (triplo 5) 15 (triplo 1) 3"), true);
                CheckValue("fn: tocca il sistema", notFn("Cubo di 2?", "8", "(defun cubo (n) (sh \"echo NO\") (* n n n)) (cubo 2) (cubo 1) 1 (cubo 3) 27"), true);
                CheckValue("fn: usa l'ora", notFn("Metà di 8?", "4", "(defun meta (n) (now) (/ n 2)) (meta 8) (meta 2) 1 (meta 6) 3"), true);
                CheckValue("fn: valore inventato", notFn("Quarto di 8?", "2", "(defun quarto (n d) (/ n d)) (quarto 8 4) (quarto 4 4) 1 (quarto 12 4) 3"), true);
                CheckValue("fn: nome già usato", notFn("Opposto di 8?", "8", "(defun abs (n) n) (abs 8) (abs 4) 4 (abs 12) 12"), true);
                CheckValue("fn: non finisce", notFn("Infinito di 8?", "8", "(defun infinito (n) (loop (setq n (+ n 1)))) (infinito 8) (infinito 4) 4 (infinito 12) 12"), true);
                Model("[fn] 44", "NO");
                Check("(know \"22 + 22?\")", "\"44\"");
                Model("Un fatto");
                Run("(know \"Chi vinse i mondiali del 1982?\")");
                CheckValue("un fatto: una richiesta sola", requests.Count, 1);
                Model("Roma");
                Run("(know \"Dove sta il Colosseo?\")");
                CheckValue("senza valori: niente istruzioni sulle funzioni", requests[0].System.Contains("[fn]"), false);

                // un file cambiato a mano non esce dal recinto
                string marker = Path.Combine(brainDir, "uscito.txt").Replace("\\", "/");
                foreach (var body in new[] { "(write-file \"" + marker + "\" \"x\")", "(funcall (symbol-function 'write-file) \"" + marker + "\" \"x\")", "(funcall 'write-file \"" + marker + "\" \"x\")",
                                             "(with-open-file (s \"" + marker + "\" :direction :output) (princ 1 s))", "(funcall (find 1 '(1)) 2)" })
                {
                    File.WriteAllText(Path.Combine(brainDir, "fn-cattivo.lisp"), "(:question \"Cattivo 1\"\n :function (defun cattivo (n) " + body + " n)\n :args (0)\n :source \"user\")");
                    Model("fermato");
                    Run("(know \"Cattivo 5\")");
                    CheckValue("recinto: " + body, requests.Count == 1 && !File.Exists(marker), true);
                    Run("(forget \"cattivo 5\")");
                }
                Check("(forget \"Quanto fa l'IVA al 99% su 1 euro?\")", "t");
                CheckValue("fn: dimenticata", Directory.GetFiles(brainDir, "fn-quanto*.lisp").Length, 0);

                // (brain-map): la scena per CorbolZ
                CheckValue("mappa: i confini", new[] { 16, 1.5, 0.25 }.Select(w => Math.Round(BrainMap.Radius(w), 6)).SequenceEqual(new[] { 0.15, 1, 2 }), true);
                var radii = Enumerable.Range(0, 400).Select(i => BrainMap.Radius(16 * Math.Pow(0.9, i))).ToList();
                CheckValue("mappa: si allontana sempre, mai fuori", radii.Zip(radii.Skip(1), (x, y) => y >= x).All(x => x) && radii.All(r => r > 0 && r < 3) && BrainMap.Radius(0) < 3, true);
                CheckValue("mappa: direzione fissa, lunga 1", BrainMap.Direction("abc").SequenceEqual(BrainMap.Direction("abc")) && Math.Abs(BrainMap.Direction("x").Sum(v => v * v) - 1) < 1e-9, true);
                // un file tenuto per un attimo da un altro programma (antivirus) non fa fallire il comando
                var held = new FileStream(Path.Combine(brainDir, "weights.txt"), FileMode.Open, FileAccess.Read, FileShare.None);
                System.Threading.ThreadPool.QueueUserWorkItem(_ => { System.Threading.Thread.Sleep(150); held.Dispose(); });
                Check("(learn \"Domanda occupata\" 1)", "1");
                Check("(forget \"Domanda occupata\")", "t");
                // gli argomenti: vicini fra loro, lontani dagli altri; una conoscenza nuova non sposta le altre
                Func<int, string, float[], BrainMap.Point> topic = (i, day, vec) => new BrainMap.Point { Id = "t" + i, Learned = day, Vector = vec };
                Func<int, float[]> axisOf = k => new[] { k == 0 ? 1f : 0f, k == 1 ? 1f : 0f, k == 2 ? 1f : 0f };
                var placed = Enumerable.Range(0, 30).Select(i => topic(i, "2026-12-0" + (1 + i % 9), axisOf(i % 3))).ToList();
                CheckValue("mappa: tre argomenti", BrainMap.Place(placed), 3);
                Func<BrainMap.Point, BrainMap.Point, double> along = (x, y) => x.Dir.Zip(y.Dir, (g, h) => g * h).Sum();
                Func<int, double> home = i => Enumerable.Range(0, 30).Where(j => j != i && j % 3 == i % 3).Max(j => along(placed[i], placed[j]));
                Func<int, double> away = i => Enumerable.Range(0, 30).Where(j => j % 3 != i % 3).Max(j => along(placed[i], placed[j]));
                CheckValue("mappa: la più vicina è dello stesso argomento", Enumerable.Range(0, 30).All(i => home(i) > away(i)), true);
                CheckValue("mappa: direzioni lunghe 1", placed.All(p => Math.Abs(p.Dir.Sum(x => x * x) - 1) < 1e-9), true);
                var before = placed.Select(p => p.Dir.Concat(new[] { p.Turn }).ToArray()).ToList();
                placed.Add(topic(99, "2026-12-16", axisOf(1)));
                placed.Add(topic(98, "2026-12-16", null));
                BrainMap.Place(placed);
                CheckValue("mappa: una nuova non sposta le altre", before.Zip(placed, (x, p) => x.SequenceEqual(p.Dir.Concat(new[] { p.Turn }))).All(x => x), true);
                CheckValue("mappa: senza vettore, direzione della domanda", placed[31].Dir.SequenceEqual(BrainMap.Direction("t98")), true);
                string sent = null, where = null;
                it.LinkHook = (app, verb, args) => { where = app + " " + verb + " " + args.Count; sent = args[1]; return "ok"; };
                Run("(learn \"Domanda {strana} \\\"con virgolette\\\"\" \"risposta segreta\")");
                Model();
                Check("(brain-map)", "t");
                CheckValue("mappa: comando", where, "CorbolZ scene 2");
                CheckValue("mappa: niente IA", requests.Count, 0);
                CheckValue("mappa: vettori degli argomenti salvati", File.Exists(Path.Combine(brainDir, "topics.bin")), true);
                CheckValue("mappa: la legenda dice gli argomenti", sent.Contains("same topic"), true);
                var realEmbed = it.DocsEmbedHook;
                it.DocsEmbedHook = ts => { throw new Exception("già calcolati"); };
                string first1 = sent;
                term.Clear();
                Check("(brain-map)", "t");
                CheckValue("mappa: la seconda volta non ricalcola, stessi posti", sent == first1 && !term.ToString().Contains("no topic"), true);
                Run("(learn \"Domanda nuova\" 1)");
                Check("(brain-map)", "t");
                CheckValue("mappa: motore guasto, si apre lo stesso", term.ToString().Contains("1 questions still have no topic"), true);
                Run("(forget \"Domanda nuova\")");
                it.DocsEmbedHook = null;
                Check("(brain-map)", "t");
                CheckValue("mappa: senza modello, niente argomenti", sent.Contains("same topic"), false);
                it.DocsEmbedHook = realEmbed;
                Check("(brain-map)", "t");
                var scene = AiJson.Parse(sent);
                CheckValue("mappa: scena privata", AiJson.Get(scene, "private"), true);
                var views = ((System.Collections.IList)AiJson.Get(scene, "views")).Cast<object>().ToList();
                CheckValue("mappa: due viste", string.Join(",", views.Select(v => AiJson.Str(v, "name"))) + " " + AiJson.Get(views[1], "flat"), "3D brain,Flat True");
                if (Environment.GetEnvironmentVariable("CORBOL_MAP") != null)
                {
                    // una memoria finta, per guardare la mappa con CorbolZ-cli /render
                    var rnd = new Random(7);
                    var fake = Enumerable.Range(0, 70).Select(i => new BrainMap.Point { Id = "k" + i, Question = "Domanda numero " + i, Answer = "Risposta " + i, Note = "peso", IsFn = i % 6 == 0, Weight = 16 * Math.Pow(rnd.NextDouble(), 4), Uses = rnd.Next(14) }).ToList();
                    File.WriteAllText(Environment.GetEnvironmentVariable("CORBOL_MAP"), BrainMap.Scene("Memoria del Lisp", fake));
                }
                CheckValue("mappa: cursore dei giorni", AiJson.Str(scene, "params", 0, "name") + " " + AiJson.Get(scene, "params", 0, "max") + " " + AiJson.Get(scene, "params", 0, "value"), "giorni 180 0");
                CheckValue("mappa: i punti seguono i giorni", views.All(v => ((System.Collections.IList)AiJson.Get(v, "objects")).Cast<object>().Where(o => AiJson.Str(o, "type") == "points").All(o => AiJson.Str(o, "x").Contains("giorni"))), true);
                var inside = Enumerable.Range(0, 500).Select(i => BrainMap.InBrain(BrainMap.Direction("k" + i), 2.999)).ToList();
                CheckValue("mappa: dentro il cervello", inside.All(p => Math.Pow(p[0] / 2.25, 2) + Math.Pow(p[1] / 2.95, 2) + Math.Pow(p[2] / 2.25, 2) < 0.85), true);
                var plane = BrainMap.OnPlane(1.2, 2);
                CheckValue("mappa: piatta, stessa distanza", Math.Abs(Math.Sqrt(plane[0] * plane[0] + plane[1] * plane[1]) - 2) < 1e-9 && plane[2] == 0, true);
                var cards = ((System.Collections.IList)AiJson.Get(scene, "cards")).Cast<System.Collections.IList>().ToList();
                foreach (var v in views)
                {
                var drawn = ((System.Collections.IList)AiJson.Get(v, "objects")).Cast<object>().Where(o => AiJson.Str(o, "type") == "points").ToList();
                CheckValue("mappa: tutte le conoscenze", drawn.Sum(o => ((System.Collections.IList)AiJson.Get(o, "data", "rows")).Count).ToString(), Run("(length (brain))").ToString());
                CheckValue("mappa: domanda e risposta al clic", drawn.SelectMany(o => ((System.Collections.IList)AiJson.Get(o, "data", "cards")).Cast<int>()).Select(k => cards[k]).Any(c => (string)c[0] == "Domanda {strana} \"con virgolette\"" && (string)c[1] == "risposta segreta"), true);
                }
                it.LinkHook = (app, verb, args) => { throw new LispError("CorbolZ: comando sconosciuto \"scene\""); };
                Check("(brain-map)", "ERRORE: brain-map: a newer CorbolZ is needed: update it");
                it.LinkHook = (app, verb, args) => { throw new Exception("non deve chiamare"); };
                it.BrainDir = brainDir + "-vuota";
                Check("(brain-map)", "nil");
                it.BrainDir = brainDir;
                it.LinkHook = null;
                CheckValue("mappa: il codice dell'IA non la apre", Interp.IsSystemFn("brain-map"), true);
            }
            finally { try { Directory.Delete(brainDir, true); } catch { } it.AiHook = null; it.DocsEmbedHook = null; it.AiHookOutside = true; }

            Section("ricorda nel pannello");
            string memDir = Path.Combine(Path.GetTempPath(), "corbol-ricorda-" + Guid.NewGuid().ToString("N"));
            bool memOn = true;
            it.BrainDir = memDir; it.BrainOnHook = () => memOn;
            try
            {
                CheckValue("senza markdown, codice intatto", Prompt.Plain("## Titolo\r\nUsa **questo** `dir`:\n```powershell\nGet-Item **a**\n```\nFine."), "Titolo\nUsa questo dir:\n\nGet-Item **a**\n\nFine.");
                CheckValue("nuova", it.BrainHasAnswer("Come elenco i file?"), false);
                CheckValue("salvata", it.BrainTeach("Come elenco i file?", "Con \"dir\"\no ls", 0), null);
                CheckValue("adesso c'è", it.BrainHasAnswer("come elenco i file"), true);
                Check("(know \"come elenco i file\")", "\"Con \\\"dir\\\"\no ls\"");
                CheckValue("dell'utente: non va in rete", File.ReadAllText(Directory.GetFiles(memDir, "*.lisp")[0]).Contains(":source \"user\""), true);
                CheckValue("password", it.BrainTeach("chiave", "password: Segreta123!", 0), "It contains a password or a key: not learned");
                CheckValue("domanda vuota", it.BrainTeach(" ? ", "x", 0), "The question is empty");
                CheckValue("a scadenza", it.BrainTeach("Prezzo del pane?", "4 euro", 7), null);
                Check("(stringp (getf (find \"Prezzo del pane?\" (brain :all t) :key (lambda (r) (getf r :question)) :test #'equal) :expires))", "t");
                CheckValue("può cambiare", Interp.BrainMayChange("Prezzo del pane?") && !Interp.BrainMayChange("Capitale d'Italia?"), true);
                memOn = false;
                CheckValue("spenta", it.BrainTeach("a", "b", 0), "The memory is off (assistant settings)");
                memOn = true;
                using (var host = new System.Windows.Forms.Form())
                using (var box = new System.Windows.Forms.RichTextBox { ReadOnly = true, DetectUrls = true })
                {
                    host.Controls.Add(box);
                    var h = host.Handle; h = box.Handle;
                    box.AppendText("Vedi https://example.com\n");
                    int p1 = ChatLink.Append(box, "★ Ricorda...");
                    box.AppendText("Altro testo e https://example.org qui\n");
                    int p2 = ChatLink.Append(box, "★ Ricorda...");
                    box.AppendText("fine\n");
                    CheckValue("link: posizioni", box.Text.Substring(p1, 12) + box.Text.Substring(p2, 12), "★ Ricorda...★ Ricorda...");
                    CheckValue("link: restano link", ChatLink.IsLink(box, p1) && ChatLink.IsLink(box, p1 + 11) && ChatLink.IsLink(box, p2 + 5), true);
                    CheckValue("link: il resto no", ChatLink.IsLink(box, p1 + 13) || ChatLink.IsLink(box, p2 + 13), false);
                }
                using (var f = new RememberForm(it, "Come elenco\ni file?", "**Nuova**"))
                {
                    CheckValue("finestra: testi", f.SavedQuestion + "|" + f.SavedAnswer, "Come elenco i file?|Nuova");
                    f.Show();
                    f.AcceptButton.PerformClick();
                    CheckValue("finestra: salvata", f.DialogResult, System.Windows.Forms.DialogResult.OK);
                    Check("(know \"come elenco i file\")", "\"Nuova\"");
                    if (Environment.GetEnvironmentVariable("CORBOL_SHOT") != null)
                        using (var bmp = new System.Drawing.Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, f.Width, f.Height)); bmp.Save(Environment.GetEnvironmentVariable("CORBOL_SHOT")); }
                }
            }
            finally { try { Directory.Delete(memDir, true); } catch { } }
            }

            Section("vedi cosa parte");
            var anon = new Anonymizer();
            anon.AddKnownValue("MARCO-LAPTOP", "PC");
            var inner = new SentEngine();
            var e = AnonEngine.Wrap(inner, anon);
            var req = new AiRequest { System = "Istruzioni per MARCO-LAPTOP" };
            req.Messages.Add(new AiMessage("user", "Chi è mario@acme.it?"));
            req.Messages.Add(new AiMessage("assistant", "Non lo so."));
            req.Messages.Add(new AiMessage("user", "MARCO-LAPTOP non scrive a mario@acme.it,\r\nvedi [ABC_1]"));
            var s = AiSent.Of(e, req);
            e.Run(req, null, System.Threading.CancellationToken.None);
            CheckValue("istruzioni come partono", s.System, inner.Seen.System);
            CheckValue("ultimo messaggio come parte", s.Message.Substring(s.LastStart), inner.Seen.Messages[2].Text.Replace("\r\n", "\n"));
            CheckValue("segnaposti nel messaggio", s.Message.Substring(s.LastStart), "[PC_1] non scrive a [EMAIL_1],\nvedi [ABC_1]");
            CheckValue("c'è anche la conversazione", s.Message.Contains("Chi è [EMAIL_1]?") && s.Message.Contains("Non lo so."), true);
            CheckValue("niente valori veri", (s.System + s.Message).Contains("MARCO") || s.Message.Contains("acme"), false);
            CheckValue("dati diversi nascosti ([ABC_1] non conta)", s.HiddenCount, 2);

            // Claude Code riceve un testo solo
            var cc = AnonEngine.Wrap(new ClaudeCodeEngine(), anon);
            s = AiSent.Of(cc, req);
            CheckValue("Claude Code: il testo di stdin", s.Message, ClaudeCodeEngine.UserText(((AnonEngine)cc).Outgoing(req)).Replace("\r\n", "\n"));
            CheckValue("Claude Code: ultimo messaggio", s.Message.Substring(s.LastStart).StartsWith("[PC_1] non scrive"), true);

            // anonimizzazione spenta, e motore sul PC: valori veri
            s = AiSent.Of(AnonEngine.Wrap(new SentEngine(), new Anonymizer(Anonymizer.Off)), req);
            CheckValue("spenta: valori veri", s.Hidden == false && s.Outside && s.System == "Istruzioni per MARCO-LAPTOP" && s.HiddenCount == 0, true);
            s = AiSent.Of(AnonEngine.Wrap(new SentEngine { Outside = false }, anon), req);
            CheckValue("locale: non esce", !s.Outside && s.System == "Istruzioni per MARCO-LAPTOP", true);
        }

        static void CheckValue(string what, object got, object expected)
        {
            total++;
            if (Equals(got, expected)) return;
            fail++;
            Console.WriteLine("FALLITO [" + section + "] " + what);
            Console.WriteLine("    dato:   " + (got == null ? "null" : got.ToString().Replace("\n", "\\n")));
            Console.WriteLine("    atteso: " + (expected == null ? "null" : expected.ToString().Replace("\n", "\\n")));
        }

        // ---------------------------------------------------------------------------
        // Usa PowerShell davvero (c'è su ogni Windows): solo comandi veloci e con risultato fisso.
        static void PowerShellData()
        {
            Section("ps (PowerShell come dati)");
            Check("(ps \"[pscustomobject]@{Nome='x'; Valore=1; Lista=@(1,2)}\")", "((:nome \"x\" :valore 1 :lista (1 2)))");
            Check("(ps \"1, 2, 3\")", "(1 2 3)");
            Check("(ps \"'è'\")", "(\"è\")");
            Check("(ps \"$null\")", "nil");
            Check("(ps \"@{a=1}\")", "((:a 1))");
            Check("(ps \"[System.DayOfWeek]::Monday | ForEach-Object { [pscustomobject]@{Giorno=$_} }\")", "((:giorno \"Monday\"))");
            Check("(->> (ps \"1..5 | ForEach-Object { [pscustomobject]@{N=$_; Pari=($_ % 2 -eq 0)} }\") (filter :pari) (mapcar :n))", "(2 4)");
            Check("(:name (car (ps \"Get-Item $env:WINDIR\")))", "\"Windows\"");
            Check("(ps \"throw 'fallito apposta'\")", "ERRORE: ps: fallito apposta");
            // il messaggio di PowerShell cambia con la lingua di Windows: lo si chiede a PowerShell stesso
            object missing = it.EvalString("(:m (car (ps \"try { Get-Item C:/non/esiste/proprio } catch { [pscustomobject]@{M=$_.Exception.Message} }\")))");
            Check("(ps \"Get-Item C:/non/esiste/proprio\")", "ERRORE: ps: " + missing);
        }

        // ---------------------------------------------------------------------------
        // Aiuto mentre si scrive: la riga degli argomenti e il nome suggerito
        // risultato: la firma con l'argomento evidenziato tra [ ], o "-" se non c'è aiuto
        static string Hint(string text)
        {
            int s, n;
            string h = it.ArgHint(text, it.GuessSymbol(LastWord(text), null), out s, out n);
            if (h == null) return "-";
            return n > 0 ? h.Substring(0, s) + "[" + h.Substring(s, n) + "]" + h.Substring(s + n) : h;
        }

        static string LastWord(string t)
        {
            int i = t.Length;
            while (i > 0 && !char.IsWhiteSpace(t[i - 1]) && "()'\"".IndexOf(t[i - 1]) < 0) i--;
            return t.Substring(i);
        }

        static void CheckHint(string text, string expected)
        {
            total++;
            string got;
            try { got = Hint(text); } catch (Exception e) { got = "ERRORE: " + e.Message; }
            if (got == expected) return;
            fail++;
            Console.WriteLine("FALLITO [" + section + "] aiuto per " + text.Replace("\n", "\\n"));
            Console.WriteLine("    dato:   " + got);
            Console.WriteLine("    atteso: " + expected);
        }

        static void Hints()
        {
            Section("aiuto mentre si scrive");
            CheckHint("(mapcar ", "(mapcar [function] list &rest lists)");
            CheckHint("(mapcar #'1+ ", "(mapcar function [list] &rest lists)");
            CheckHint("(mapcar #'1+ '(1 2) '(3", "(mapcar function list &rest [lists])");
            CheckHint("(mapc", "(mapc function list &rest lists)");
            CheckHint("(mapca", "(mapcan function list &rest lists)");
            CheckHint("(if (> x 1) ", "(if test [then] &optional else)");
            CheckHint("(if (> x 1) 2 ", "(if test then &optional [else])");
            CheckHint("(let ((x ", "(let [((var value)...)] &body body)");
            CheckHint("(let ((x 1)) ", "(let ((var value)...) &body [body])");
            CheckHint("(member 3 l :te", "(member item list &key [test] key)");
            CheckHint("(member 3 l :test ", "(member item list &key [test] key)");
            CheckHint("(setq a 1 b ", "(setq var [value] ...)");
            CheckHint("(setq a 1 ", "(setq [var] value ...)");
            CheckHint("(cond (a 1) ", "(cond [(test form...)...])");
            CheckHint("(format t \"(ciao ", "-");
            CheckHint("'(mapcar ", "-");
            CheckHint("(list 1 ; (mapcar ", "-");
            CheckHint("(+ 1 (* 2 ", "(* &rest [numbers])");
            CheckHint("(+ 1 (* 2 3) ", "(+ &rest [numbers])");
            CheckHint("(nonesiste 1 ", "-");
            Run("(defun area (base altezza &optional (scala 1) &key unita) (* base altezza scala))");
            CheckHint("(area 2 ", "(area base [altezza] &optional scala &key unita)");
            Run("(defmacro con-tempo (nome &body corpo) `(progn ,@corpo))");
            CheckHint("(con-tempo x ", "(con-tempo nome &rest [corpo])");
            CheckHint("(cadr ", "(cadr [x])");
            Check("(progn (defun pippo-unico-123 () 1) 'ok)", "ok");
            total++;
            if (it.GuessSymbol("pippo-un", null) != "pippo-unico-123") { fail++; Console.WriteLine("FALLITO [" + section + "] GuessSymbol pippo-un"); }
            total++;
            if (it.GuessSymbol("mapc", null) != "mapcan") { fail++; Console.WriteLine("FALLITO [" + section + "] GuessSymbol mapc: " + it.GuessSymbol("mapc", null)); }
        }

        // ---------------------------------------------------------------------------
        // Esempi presi da wiki/Lisp-guide.md: se cambiano lì, aggiornarli qui.
        static void GuideExamples()
        {
            Section("esempi della guida");
            string note = Path.Combine(Path.GetTempPath(), "corbol-note-prova.txt");
            try
            {
                Check("(with-output-to-string (s)\n  (format s \"~a righe\" 3) (terpri s))", "\"3 righe\n\"");
                Check("(with-input-from-string (s \"uno\ndue\")\n  (list (read-line s) (read-line s)))", "(\"uno\" \"due\")");
                Check("(with-open-file (f \"corbol-note-prova.txt\" :direction :output :if-exists :supersede)\n  (format f \"Fatto il ~a~%\" (now)))", null);
                Check("(with-open-file (f \"corbol-note-prova.txt\")\n  (length (loop for riga = (read-line f nil) while riga collect riga)))", "1");
                Check("(loop for x in '(2 4 6) always (evenp x))", "t");
                Check("(loop named fuori for i from 1 do (loop for j from 1 do (when (= (* i j) 6) (return-from fuori (list i j)))))", "(1 6)");
                Check("(let ((a 1) (b 2)) (psetq a b b a) (list a b))", "(2 1)");
                Check("(typecase 'x ((or symbol character) 'ok))", "ok");
                Run("(defvar *rientro* 0) (defun stampa (s) (format t \"~a~a~%\" (make-string *rientro* :initial-element #\\space) s))");
                CheckOutput("(let ((*rientro* 4)) (stampa \"rientrato\")) (stampa \"normale\")", "    rientrato\nnormale\n");
            }
            finally { try { File.Delete(note); } catch { } }
        }
    }
}
