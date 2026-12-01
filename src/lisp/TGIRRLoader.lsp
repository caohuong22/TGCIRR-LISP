;;; TGIRR master loader - nap cac Lisp cung thu muc voi loader.
;;; Ham dung chung nam trong TGIRRLoaderCore.lsp.
(vl-load-com)

(if (not (boundp 'TGIRR:DISABLED-LIST))
  ((lambda (/ f)
     (setq f (findfile "TGIRRLoaderCore.lsp"))
     (if (and (not f) (setq f (findfile "TGIRRLoader.lsp")))
       (setq f (strcat (vl-filename-directory f) "\\TGIRRLoaderCore.lsp")))
     (if (and f (findfile f)) (vl-catch-all-apply 'load (list f))))))

;; Thu tu uu tien: (1) thu muc chua chinh loader, (2) bundle AutoCAD trong
;; APPDATA, (3) bundle trong PROGRAMDATA, (4) ROAMABLEROOTPREFIX (cuoi cung).
(defun TGIRR:LOADER-DIR (/ out current d)
  (setq out nil)
  (setq current (findfile "TGIRRLoader.lsp"))
  (if current
    (setq out (append out (list (vl-filename-directory current)))))
  (foreach root (list (getenv "APPDATA") (getenv "PROGRAMDATA"))
    (if (and root (= (type root) 'STR) (> (strlen root) 0))
      (setq out (append out
        (list (strcat root "\\Autodesk\\ApplicationPlugins\\TGIRR_CAD_LISP.bundle\\Contents\\Lisp"))))))
  (setq out (append out (list (getvar "ROAMABLEROOTPREFIX"))))
  (setq d nil)
  (foreach dir out
    (if (and (not d) dir (= (type dir) 'STR) (> (strlen dir) 0) (TGIRR:DIR-EXISTS dir))
      (setq d dir)))
  d)

(defun TGIRR:LOAD-FILE (folder name / path result)
  (setq path (strcat folder "\\" name))
  (if (findfile path)
    (progn
      (setq result (vl-catch-all-apply 'load (list path)))
      (if (vl-catch-all-error-p result)
        (prompt (strcat "\nTGIRR: Khong nap duoc " name " - " (vl-catch-all-error-message result)))
        (prompt (strcat "\nTGIRR: Da nap " name))))
    (prompt (strcat "\nTGIRR: Khong tim thay " path))))

;; Nap file neu con it nhat mot lenh bat; sau do go cac lenh da tat.
(defun TGIRR:LOAD-GROUP (folder name commands forms / disabled count)
  (setq disabled (TGIRR:DISABLED-LIST))
  (setq count 0)
  (foreach cmd commands
    (if (not (member cmd disabled)) (setq count (1+ count))))
  (if (> count 0)
    (TGIRR:LOAD-FILE folder name)
    (prompt (strcat "\nTGIRR: Bo qua " name " (tat toan bo lenh trong file).")))
  (if (> count 0)
    (foreach pair forms
      (if (member (car pair) disabled)
        (progn
          (vl-catch-all-apply 'eval (list (cadr pair)))
          (prompt (strcat "\nTGIRR: " (car pair) " da tat trong TGIRRSETTINGS.")))))))

;; Bao trang thai nap ra dong lenh (dung khi can chan doan).
(defun TGIRR:STATUS (/ disabled total folder atoms)
  (setq disabled (TGIRR:DISABLED-LIST))
  (setq total (if *TGIRR:ALL-COMMANDS* (length *TGIRR:ALL-COMMANDS*) 0))
  (setq folder (if TGIRR:LISP-DIR TGIRR:LISP-DIR "(chua biet)"))
  (setq atoms (vl-catch-all-apply 'atoms-family (list 1)))
  (if (vl-catch-all-error-p atoms) (setq atoms nil))
  (prompt (strcat "\n[TGIRR] Thu muc LISP: " folder))
  (prompt (strcat "\n[TGIRR] So lenh dang tat: " (itoa (length disabled)) "/" (itoa total)))
  (if (> (length disabled) 0)
    (prompt (strcat "\n[TGIRR] Dang tat: " (TGIRR:JOIN disabled ", "))))
  (prompt (strcat "\n[TGIRR] SBS=" (TGIRR:HAS-COMMAND atoms "C:SBS")
                  "  HBD=" (TGIRR:HAS-COMMAND atoms "C:HBD")
                  "  TL=" (TGIRR:HAS-COMMAND atoms "C:TL")))
  (princ))

(defun TGIRR:HAS-COMMAND (atoms name)
  (if (and atoms (member name atoms)) "co" "KHONG"))

;; GO cac lenh da tat. Viet truc tiep tung lenh, khong dung eval/read.
(defun TGIRR:APPLY-SETTINGS (/ disabled)
  (setq disabled (TGIRR:DISABLED-LIST))
  (if (member "SBS" disabled) (setq C:SBS nil))
  (if (member "SBSE" disabled) (setq C:SBSE nil))
  (if (member "SCH" disabled) (setq C:SCH nil))
  (if (member "HBD" disabled) (setq C:HBD nil))
  (if (member "JH" disabled) (setq C:JH nil))
  (if (member "SP2PL" disabled) (setq C:SP2PL nil))
  (if (member "DOITEXT" disabled) (setq C:DOITEXT nil))
  (if (member "DOIMTEXT" disabled) (setq C:DOIMTEXT nil))
  (if (member "KHO" disabled) (setq C:KHO nil))
  (if (member "TENBV" disabled) (setq C:TENBV nil))
  (if (member "FIXLAYOUT" disabled) (setq C:FIXLAYOUT nil))
  (if (member "TGIRRBAR" disabled) (setq C:TGIRRBAR nil))
  (if (> (length disabled) 0)
    (prompt (strcat "\nTGIRR: Dang tat theo TGIRRSETTINGS: " (TGIRR:JOIN disabled ", "))))
  (princ))

;; Nap lai cac file LISP roi ap dung cai dat bat/tat.
(defun TGIRR:RELOAD (/ folder)
  (setq folder (TGIRR:LOADER-DIR))
  (if folder
    (progn
      (setq TGIRR:LISP-DIR folder)
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "TGIRRLoaderCore.lsp"))
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "TGIRRSTRINGS.lsp"))
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "SBS.lsp"))
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "HBD.lsp"))
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "DOITEXT.lsp"))
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "KHO.lsp"))
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "QLDIM.lsp"))
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "FIXLAYOUT.lsp"))
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "TGIRRBAR.lsp"))
      (TGIRR:APPLY-SETTINGS)
      (TGIRR:SAFE '(TGIRR:LOAD-FILE TGIRR:LISP-DIR "TGIRRCOMMANDS.lsp"))
      (TGIRR:WARN-IF-ALL-OFF)
      (prompt "\nTGIRR: Da nap lai LISP theo cai dat hien tai.")
      (prompt (strcat "\nTGIRR CAD LISP: Thu muc " TGIRR:LISP-DIR)))
    (prompt "\nTGIRR: Khong tim thay thu muc LISP."))
  (princ))

(defun TGIRR:UNDEF (name / result sym)
  (setq result (vl-catch-all-apply 'read (list (strcat "C:" name))))
  (if (vl-catch-all-error-p result)
    nil
    (progn
      (setq sym result)
      (if sym
        (progn
          (vl-catch-all-apply 'eval (list (list 'setq sym nil)))
          t)
        nil))))

(defun TGIRR:DROP (/ disabled count)
  (setq disabled (TGIRR:DISABLED-LIST))
  (setq count 0)
  (foreach name disabled
    (if (TGIRR:UNDEF name) (setq count (1+ count))))
  (prompt (strcat "\nTGIRR: Da go " (itoa count) " lenh dang tat khoi phien hien tai."))
  (princ))

(defun c:TGIRRSTATUS () (TGIRR:STATUS))
(defun c:TGIRRLOAD () (TGIRR:RELOAD))
(defun c:TGIRRRELOAD () (TGIRR:RELOAD))
(defun c:TGIRRDROP () (TGIRR:DROP))

;; Khi khoi dong: manifest da nap cac file .lsp, o day chi go lenh bi tat va tao shim .NET.
(TGIRR:SAFE '(progn
  (setq TGIRR:LISP-DIR (TGIRR:LOADER-DIR))
  (TGIRR:LOAD-FILE TGIRR:LISP-DIR "TGIRRSTRINGS.lsp")
  (TGIRR:APPLY-SETTINGS)
  (TGIRR:LOAD-FILE TGIRR:LISP-DIR "TGIRRCOMMANDS.lsp")
  (TGIRR:WARN-IF-ALL-OFF)))
(prompt "\nTGIRR: Bat/tat nap tung lenh bang TGIRRSETTINGS (trang thai: TGIRRSTATUS).")
(princ)
