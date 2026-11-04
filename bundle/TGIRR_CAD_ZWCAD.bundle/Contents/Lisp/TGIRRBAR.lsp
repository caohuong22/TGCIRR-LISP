;;; ==========================================================================
;;; TGIRR CAD LISP - LENH TGIRRBAR
;;; Bat thanh cong cu icon native (***TOOLBARS trong TGIRR_CAD.mnu).
;;;
;;; - Tu them thu muc chua .mnu + icon BMP vao Support File Search Path.
;;; - Tu MENULOAD menu TGIRR neu chua nap (khong nap lai neu da co).
;;; - Bat toolbar "TGIRR CAD" (-TOOLBAR ... _Show).
;;;
;;; Tuong thich: AutoCAD, ZWCAD, GstarCAD
;;; ==========================================================================

(vl-load-com)
;; Bao ve neu TGIRRSTRINGS.lsp chua duoc nap
(if (not (boundp '*TGIRR:STRINGS*))
  (vl-catch-all-apply 'load (list "TGIRRSTRINGS.lsp")))
(if (not TGIRR:STR)
  (defun TGIRR:STR (key / pair)
    (if (and (boundp '*TGIRR:STRINGS*) *TGIRR:STRINGS* (setq pair (assoc key *TGIRR:STRINGS*)))
      (cdr pair)
      key)))

;; Thu muc chua TGIRR_CAD.mnu + icon BMP
(defun tgirr:bar-dir (/ dirs f d out)
  (setq dirs '())
  ;; 1. Da nam trong Support File Search Path (hoac load bang duong dan day du)
  (foreach name '("TGIRR_CAD.mnu" "TGIRRLoader.lsp" "TGIRRLoaderG.lsp"
                  "TGIRRLoaderZ.lsp" "DOITEXT.lsp" "TGIRRBAR.lsp")
    (if (setq f (findfile name))
      (setq dirs (cons (vl-filename-directory f) dirs))))
  ;; 2. Thu muc loader da luu lai khi chay TGIRRLOAD (thu muc goc va \Lisp)
  (foreach v (list TGIRR:LISP-DIR *TGIRR:G-ROOT* *TGIRR:ZW-ROOT*)
    (if (and v (= (type v) 'STR) (> (strlen v) 0))
      (setq dirs (cons (strcat v "\\Lisp") (cons v dirs)))))
  ;; 3. AutoCAD nap .bundle truc tiep, nhung Contents\Lisp khong mac dinh
  ;; nam trong Support File Search Path. Dung duong dan bundle chuan de
  ;; TGIRRBAR van tim thay menu/icon ngay sau khi cai moi.
  (foreach root (list (getenv "APPDATA") (getenv "PROGRAMDATA"))
    (if (and root (= (type root) 'STR) (> (strlen root) 0))
      (setq dirs
        (cons (strcat root "\\Autodesk\\ApplicationPlugins\\TGIRR_CAD_LISP.bundle\\Contents\\Lisp") dirs))))
  (setq out nil)
  (foreach d dirs
    (if (and (not out) d (= (type d) 'STR)
             (findfile (strcat d "\\TGIRR_CAD.mnu")))
      (setq out d)))
  out)

;; Tach chuoi theo 1 ky tu ngan cach
(defun tgirr:bar-split (str sep / pos out)
  (setq out '())
  (while (setq pos (vl-string-search sep str))
    (setq out (append out (list (substr str 1 pos)))
          str (substr str (+ pos 1 (strlen sep)))))
  (append out (list str)))

;; Them 1 thu muc vao Support File Search Path (bien ACAD) neu chua co
(defun tgirr:bar-add-path (dir / acad found)
  (if (and dir (= (type dir) 'STR) (> (strlen dir) 0))
    (progn
      (setq acad (getenv "ACAD"))
      (if (null acad) (setq acad ""))
      (foreach p (vl-remove "" (mapcar 'strcase (tgirr:bar-split acad ";")))
        (if (= p (strcase dir)) (setq found T)))
      (if (not found)
        (setenv "ACAD" (if (= acad "") dir (strcat acad ";" dir)))))))

(defun tgirr:bar-menu-loaded-p (/ grp)
  (vl-catch-all-apply '(lambda () (setq grp (menugroup "TGIRR"))))
  (if (and grp (= (type grp) 'STR)) grp nil))

(defun c:TGIRRBAR (/ dir mnu grp res active)

  (prompt "\n===========================================================")
  (prompt (TGIRR:STR "BAR_N_TGIRR_TGIRRBAR_BAT_THANH_C"))
  (prompt "\n===========================================================")

  (setq dir (tgirr:bar-dir))
  (cond
    ((null dir)
      (prompt (TGIRR:STR "BAR_N_TGIRRBAR_KHONG_TIM_THAY_TH"))
      (prompt (TGIRR:STR "BAR_N_TGIRRBAR_HAY_COPY_TGIRR_CA")))

    (t
      (setq mnu (strcat dir "\\TGIRR_CAD.mnu"))
      (tgirr:bar-add-path dir)

      (setq grp (tgirr:bar-menu-loaded-p))
      (if (not grp)
        (progn
          (setq res (vl-catch-all-apply '(lambda () (command "_.MENULOAD" mnu))))
          (if (vl-catch-all-error-p res)
            (prompt (strcat (TGIRR:STR "BAR_N_TGIRRBAR_NAP_MENU_LOI") (vl-catch-all-error-message res)))
            (setq grp (tgirr:bar-menu-loaded-p)))))

      (cond
        ((not grp)
          (prompt (TGIRR:STR "BAR_N_TGIRRBAR_CHUA_NAP_DUOC_MEN"))
          (prompt (strcat (TGIRR:STR "BAR_N_TGIRRBAR_GO_MENULOAD_VA_CH") mnu)))

        (t
          ;; -TOOLBAR collects one or more toolbar names first. Empty input
          ;; ends that list; without it, _Show is parsed as another name and
          ;; CAD remains stuck at "Enter toolbar name or [ALL]".
          (setq res (vl-catch-all-apply
                      '(lambda () (command "_.-TOOLBAR" "TGIRR CAD" "" "_Show"))))
          ;; -TOOLBAR khong nem loi Lisp khi khong tim thay thanh; no giu
          ;; command prompt dang mo. Kiem tra bit 1 de tranh bao thanh cong sai.
          (setq active (logand 1 (getvar "CMDACTIVE")))
          (if (or (vl-catch-all-error-p res) (/= active 0))
            (progn
              (prompt (TGIRR:STR "BAR_N_TGIRRBAR_DA_NAP_MENU_NHUNG"))
              (prompt (TGIRR:STR "BAR_N_TGIRRBAR_NHAN_ESC_NEU_CAD_")))
            (prompt (TGIRR:STR "BAR_N_TGIRRBAR_DA_BAT_THANH_CONG")))))
    )
  )
  ;; Dam bao toan bo lenh TGIRR da duoc nap sau khi bat toolbar
  (if (null c:TL)
    (cond
      ((findfile "TGIRRLoaderG.lsp")
       (load "TGIRRLoaderG.lsp")
       (if c:TGIRRLOAD (c:TGIRRLOAD)))
      ((findfile "TGIRRLoaderZ.lsp")
       (load "TGIRRLoaderZ.lsp")
       (if c:TGIRRLOAD (c:TGIRRLOAD)))
      ((findfile "TGIRRLoader.lsp")
       (load "TGIRRLoader.lsp")
       (if c:TGIRRLOAD (c:TGIRRLOAD)))
      ((findfile "TGIRRCOMMANDS.lsp")
       (load "TGIRRCOMMANDS.lsp"))))
  (princ)
)

;; Alias ngan gon
(defun c:TGIRRTB () (c:TGIRRBAR))

(prompt (TGIRR:STR "BAR_NTGIRR_CAD_LISP_DA_NAP_LENH_"))
(princ)
