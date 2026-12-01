;;; TGIRR CAD - ZWCAD loader
;;; Nap cac lenh LISP va DLL .NET cho ZWCAD.
;;; Ham dung chung nam trong TGIRRLoaderCore.lsp.
(vl-load-com)

(if (not (boundp 'TGIRR:DISABLED-LIST))
  ((lambda (/ f)
     (setq f (findfile "TGIRRLoaderCore.lsp"))
     (if (and (not f) (setq f (findfile "TGIRRLoaderZ.lsp")))
       (setq f (strcat (vl-filename-directory f) "\\TGIRRLoaderCore.lsp")))
     (if (and f (findfile f)) (vl-catch-all-apply 'load (list f))))))

;; Bao ve neu TGIRRSTRINGS.lsp chua duoc nap
(defun TGIRR:ENSURE-STRINGS (/ f)
  (if (or (not (boundp '*TGIRR:STRINGS*)) (null *TGIRR:STRINGS*))
    (progn
      (setq f (findfile "TGIRRSTRINGS.lsp"))
      (if (not f)
        (if (setq f (findfile "TGIRRLoaderZ.lsp"))
          (setq f (strcat (vl-filename-directory f) "\\TGIRRSTRINGS.lsp"))))
      (if (and f (findfile f))
        (vl-catch-all-apply 'load (list f))))))
(TGIRR:ENSURE-STRINGS)
(if (not TGIRR:STR)
  (defun TGIRR:STR (key / pair)
    (TGIRR:ENSURE-STRINGS)
    (if (and (boundp '*TGIRR:STRINGS*) *TGIRR:STRINGS* (setq pair (assoc key *TGIRR:STRINGS*)))
      (cdr pair)
      key)))

;; Xac dinh thu muc goc - KHONG dung ROAMABLEROOTPREFIX (de tranh duong dan bi loi).
(defun TGIRR:ZW-DIR (/ dll loader)
  (cond
    (*TGIRR:ZW-ROOT*)
    ((getenv "TGIRR_CAD_DIR_Z"))
    ((setq dll (TGIRR:FINDFILE-SAFE "TGIRR.Zwcad.dll"))
     (vl-filename-directory dll))
    ((setq loader (TGIRR:FINDFILE-SAFE "TGIRRLoaderZ.lsp"))
     (vl-filename-directory loader))
    (t nil)))

(defun TGIRR:ZW-CANDIDATES (/ base parent lst d)
  (setq base (TGIRR:TRIM-SLASH (TGIRR:ZW-DIR)))
  (setq lst nil)
  (if base
    (progn
      (setq lst (list base))
      (setq parent (TGIRR:TRIM-SLASH (vl-filename-directory base)))
      (foreach d (list (strcat base "\\Lisp") (strcat base "\\Windows"))
        (if (TGIRR:DIR-EXISTS d) (setq lst (cons d lst))))
      (if (and parent (/= (strcase parent) (strcase base)))
        (foreach d (list (strcat parent "\\Lisp") (strcat parent "\\Windows"))
          (if (and (TGIRR:DIR-EXISTS d) (not (member d lst)))
            (setq lst (cons d lst)))))))
  (reverse lst))

(defun TGIRR:ZW-FIND (name / result)
  (setq result nil)
  (foreach d (TGIRR:ZW-CANDIDATES)
    (if (and (not result) d)
      (setq result (TGIRR:FINDFILE-SAFE (strcat d "\\" name)))))
  result)

(defun TGIRR:ZW-LOAD-FILE (name / path result)
  (setq path (TGIRR:ZW-FIND name))
  (if path
    (progn
      (setq result (vl-catch-all-apply 'load (list path)))
      (if (vl-catch-all-error-p result)
        (prompt (strcat (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_LOAD_LOI") name " - " (vl-catch-all-error-message result)))
        (prompt (strcat (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_DA_NAP") path))))
    (prompt (strcat (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_KHONG_TIM_THAY") name))))

(defun TGIRR:ZW-NETLOAD (name / path result)
  (setq path (TGIRR:ZW-FIND name))
  (if path
    (progn
      ;; ZWCAD can Enter ket thuc NETLOAD de tranh "Function cancelled".
      (setq result (vl-catch-all-apply '(lambda () (command "_.NETLOAD" path ""))))
      (if (vl-catch-all-error-p result)
        (prompt (strcat (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_NETLOAD_LOI") name " - " (vl-catch-all-error-message result)))
        (prompt (strcat "\nTGIRR ZWCAD: NETLOAD ok " path))))
    (prompt (strcat (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_KHONG_TIM_THAY_") name))))

(defun TGIRR:ZW-LOAD-GROUP (name commands forms / disabled count)
  (setq disabled (TGIRR:DISABLED-LIST))
  (setq count 0)
  (foreach cmd commands
    (if (not (member cmd disabled)) (setq count (1+ count))))
  (if (> count 0)
    (TGIRR:ZW-LOAD-FILE name)
    (prompt (strcat "\nTGIRR ZWCAD: Bo qua " name " (tat toan bo lenh trong file).")))
  (if (> count 0)
    (foreach pair forms
      (if (member (car pair) disabled)
        (progn
          (vl-catch-all-apply 'eval (list (cadr pair)))
          (prompt (strcat "\nTGIRR ZWCAD: " (car pair) " da tat trong TGIRRSETTINGS.")))))))

(defun c:TGIRRLOAD (/ root)
  (setq root (TGIRR:ZW-DIR))
  (setq *TGIRR:ZW-ROOT* root)
  (if (not root)
    (progn
      (prompt (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_CHUA_BIET_THU_M"))
      (princ))
    (progn
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-FILE "TGIRRLoaderCore.lsp"))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-FILE "TGIRRSTRINGS.lsp"))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-GROUP "SBS.lsp" '("SBS" "SBSE" "SCH")
        '(("SBS" (setq C:SBS nil)) ("SBSE" (setq C:SBSE nil)) ("SCH" (setq C:SCH nil)))))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-GROUP "HBD.lsp" '("HBD" "JH" "SP2PL")
        '(("HBD" (setq C:HBD nil)) ("JH" (setq C:JH nil)) ("SP2PL" (setq C:SP2PL nil)))))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-GROUP "DOITEXT.lsp" '("DOITEXT" "DOIMTEXT")
        '(("DOITEXT" (setq C:DOITEXT nil)) ("DOIMTEXT" (setq C:DOIMTEXT nil)))))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-GROUP "KHO.lsp" '("KHO" "TENBV")
        '(("KHO" (setq C:KHO nil)) ("TENBV" (setq C:TENBV nil)))))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-GROUP "QLDIM.lsp" '("QLD" "QLDX" "QLDH")
        '(("QLD" (setq C:QLD nil)) ("QLDX" (setq C:QLDX nil)) ("QLDH" (setq C:QLDH nil)))))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-GROUP "FIXLAYOUT.lsp" '("FIXLAYOUT")
        '(("FIXLAYOUT" (setq C:FIXLAYOUT nil)))))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-GROUP "TGIRRBAR.lsp" '("TGIRRBAR")
        '(("TGIRRBAR" (setq C:TGIRRBAR nil)))))
      (TGIRR:SAFE '(TGIRR:ZW-LOAD-FILE "TGIRRCOMMANDS.lsp"))
      (TGIRR:WARN-IF-ALL-OFF)
      (TGIRR:ZW-NETLOAD "TGIRR.Zwcad.dll")
      (prompt (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_DA_NAP_PLUGIN_D"))
      (prompt (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_HAY_GO_TGIRRPAL"))
      (prompt (strcat (TGIRR:STR "LOAD_Z_NTGIRR_CAD_CHO_ZWCAD_THU_MUC") root))
      (princ))))

(defun c:TGIRRSETDIR (/ f d)
  (setq f (getfiled (TGIRR:STR "LOAD_Z_CHON_FILE_TGIRR_ZWCAD_DLL_DE") "" "dll" 0))
  (if f
    (progn
      (setq d (vl-filename-directory f))
      (setenv "TGIRR_CAD_DIR_Z" d)
      (setq *TGIRR:ZW-ROOT* d)
      (prompt (strcat (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_DA_DAT_THU_MUC") d (TGIRR:STR "LOAD_Z_N_GO_TGIRRLOAD_DE_NAP_DAY_DU"))))
    (prompt (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_HUY_CHON_THU_MU")))
  (princ))

(prompt (TGIRR:STR "LOAD_Z_NTGIRR_ZWCAD_GO_TGIRRSETDIR_"))
(princ)
