;;; TGIRRCOMMANDS.lsp - SINH TU DONG tu src/catalog/tools.json (scripts/gen-catalog.ps1).
;;; KHONG sua tay file nay.
;;;
;;; Cac lenh .NET (TL, TGN, TNET, TGL, TGLADD, CPLUS, VDNG, CVPL...) duoc dang ky
;;; duoi ten noi bo TGIRR<CMD> de khong bao gio trung voi LISP cua nguoi dung.
;;; File nay tao lai ten quen thuoc c:<CMD> nhung chi khi lenh con duoc bat trong
;;; TGIRRSETTINGS (xem TGIRR:LOAD-ENABLED-P trong loader).
(vl-load-com)
;; Tu dong tim va nap TGIRRSTRINGS.lsp neu chua co
(defun TGIRR:ENSURE-STRINGS (/ f)
  (if (or (not (boundp '*TGIRR:STRINGS*)) (null *TGIRR:STRINGS*))
    (progn
      (setq f (findfile "TGIRRSTRINGS.lsp"))
      (if (not f)
        (if (setq f (findfile "TGIRRCOMMANDS.lsp"))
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

;; Doc cai dat bat/tat (file nay tu doc duoc, khong phu thuoc loader).
(defun TGIRR:CMDSET-FILE (/ appdata)
  (setq appdata (getenv "APPDATA"))
  (if (and appdata (> (strlen appdata) 0))
    (strcat appdata "\\TGIRR\\load-settings.txt")
    nil))

(defun TGIRR:CMDSET-TOKENS (text / pos out tok)
  (setq out nil)
  (while (and text (setq pos (vl-string-search "," text)))
    (setq tok (substr text 1 pos)
          text (substr text (+ pos 2)))
    (if (> (strlen tok) 0) (setq out (cons tok out))))
  (if (and text (> (strlen text) 0)) (setq out (cons text out)))
  (reverse out))

(defun TGIRR:CMDSET-DISABLED (/ path fh line rest pos)
  (setq path (TGIRR:CMDSET-FILE))
  (setq line nil)
  (if (and path (findfile path) (setq fh (open path "r")))
    (progn
      (setq line (read-line fh))
      (close fh)))
  (setq rest (if (and line (= (substr line 1 2) "v1")) (substr line 3) line))
  (setq rest (if rest (vl-string-left-trim " \t" rest) ""))
  (setq pos (if (= (strcase (substr rest 1 9)) "DISABLED=") 1 nil))
  (if pos (TGIRR:CMDSET-TOKENS (substr rest 10)) nil))

(defun TGIRR:LOAD-ENABLED-P (id)
  (not (member id (TGIRR:CMDSET-DISABLED))))

;; Toan bo lenh TGIRR quan ly duoc (de canh bao khi tat sach).
(setq *TGIRR:ALL-COMMANDS* (list "HBD" "JH" "SP2PL" "CVPL" "SBS" "SBSE" "SCH" "VDNG" "TNET" "TGL" "TGLADD" "TL" "TDL" "QLD" "TGN" "CPLUS" "DOITEXT" "DOIMTEXT" "KHO" "TENBV" "DANHMUC" "IN" "FIXLAYOUT"))

(defun TGIRR:RUN (command / doc)
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
  (vla-SendCommand doc (strcat command " ")))

;; Lenh kieu "chon truoc roi bam nut" (keepSelection): chay lenh .NET ngay khi dang
;; co pickset. Luu y: phan lon CAD khong cho lenh long nhau thay pickset, nen
;; rieng TL con tu cong chieu dai trong LISP (xem TGIRR:TL-SUM-PRESELECT).
(defun TGIRR:RUN-KEEP-SELECTION (cmd / ss)
  (if (and (setq ss (ssget "_I")) (> (sslength ss) 0))
    (command cmd)
    (TGIRR:RUN cmd)))

;; TL: pickset KHONG truyen qua duoc lenh long nhau (SelectImplied ben .NET khong
;; thay doi tuong da chon truoc), nen khi da chon thi cong ngay trong LISP;
;; chua chon gi thi moi goi TGIRRTL de hoi chon.
(defun TGIRR:TL-DIST (e / p d)
  (setq p (vl-catch-all-apply 'vlax-curve-getEndParam (list e)))
  (if (not (vl-catch-all-error-p p))
    (setq d (vl-catch-all-apply 'vlax-curve-getDistAtParam (list e p))))
  (if (and (numberp d) (> d 0)) d 0.0))

(defun TGIRR:TL-TEXT (x / s)
  (setq s (rtos x 2 4))
  (while (and (> (strlen s) 1) (= (substr s (strlen s) 1) "0"))
    (setq s (substr s 1 (1- (strlen s)))))
  (if (and (> (strlen s) 0) (= (substr s (strlen s) 1) "."))
    (setq s (substr s 1 (1- (strlen s)))))
  (if (or (= s "") (= s "-")) "0" s))

(defun TGIRR:TL-SUM-PRESELECT (/ all ss i total msg)
  (setq all (ssget "_I"))
  (if (and all (> (sslength all) 0))
    (progn
      (setq ss (ssget "_I" '((0 . "LINE,ARC,CIRCLE,POLYLINE,LWPOLYLINE,ELLIPSE,SPLINE"))))
      (setq i 0 total 0.0)
      (if ss
        (while (< i (sslength ss))
          (setq total (+ total (TGIRR:TL-DIST (ssname ss i)))
                i (1+ i))))
      (setq msg (strcat (TGIRR:STR "TL_TOTAL_LEN") (TGIRR:TL-TEXT total)))
      (princ (strcat "\n" msg))
      (alert msg)
      T)
    nil))

;; CVPL -> TGIRRCVPL
(if (TGIRR:LOAD-ENABLED-P "CVPL") (defun c:CVPL () (TGIRR:RUN-KEEP-SELECTION "TGIRRCVPL")))
(if (TGIRR:LOAD-ENABLED-P "CVPL") (defun c:CVP () (TGIRR:RUN-KEEP-SELECTION "TGIRRCVPL")))
(if (TGIRR:LOAD-ENABLED-P "CVPL") (defun c:CVPLG () (TGIRR:RUN-KEEP-SELECTION "TGIRRCVPL")))
(if (TGIRR:LOAD-ENABLED-P "CVPL") (defun c:CV2PL () (TGIRR:RUN-KEEP-SELECTION "TGIRRCVPL")))
;; VDNG -> TGIRRVDNG
(if (TGIRR:LOAD-ENABLED-P "VDNG") (defun c:VDNG () (TGIRR:RUN "TGIRRVDNG")))
;; TNET -> TGIRRTNET
(if (TGIRR:LOAD-ENABLED-P "TNET") (defun c:TNET () (TGIRR:RUN "TGIRRTNET")))
;; TGL -> TGIRRTGL
(if (TGIRR:LOAD-ENABLED-P "TGL") (defun c:TGL () (TGIRR:RUN "TGIRRTGL")))
;; TGLADD -> TGIRRTGLADD
(if (TGIRR:LOAD-ENABLED-P "TGLADD") (defun c:TGLADD () (TGIRR:RUN "TGIRRTGLADD")))
;; TL -> TGIRRTL
(if (TGIRR:LOAD-ENABLED-P "TL") (defun c:TL () (if (not (TGIRR:TL-SUM-PRESELECT)) (TGIRR:RUN "TGIRRTL"))))
;; TDL -> TGIRRTDL
(if (TGIRR:LOAD-ENABLED-P "TDL") (defun c:TDL () (TGIRR:RUN-KEEP-SELECTION "TGIRRTDL")))
;; TGN -> TGIRRTGN
(if (TGIRR:LOAD-ENABLED-P "TGN") (defun c:TGN () (TGIRR:RUN "TGIRRTGN")))
;; CPLUS -> TGIRRCPLUS
(if (TGIRR:LOAD-ENABLED-P "CPLUS") (defun c:CPLUS () (TGIRR:RUN "TGIRRCPLUS")))
;; DANHMUC -> TGIRRDANHMUC
(if (TGIRR:LOAD-ENABLED-P "DANHMUC") (defun c:DANHMUC () (TGIRR:RUN "TGIRRDANHMUC")))
;; IN -> TGIRRIN
(if (TGIRR:LOAD-ENABLED-P "IN") (defun c:IN () (TGIRR:RUN "TGIRRIN")))
(if (TGIRR:LOAD-ENABLED-P "IN") (defun c:TGIRRIN () (TGIRR:RUN "TGIRRIN")))

;; Go cac lenh LISP bi tat (file .lsp da duoc manifest nap truoc file nay).
;; Viet truc tiep tung lenh, khong dung eval/read.
(if (not (TGIRR:LOAD-ENABLED-P "SBS")) (setq C:SBS nil))
(if (not (TGIRR:LOAD-ENABLED-P "SBSE")) (setq C:SBSE nil))
(if (not (TGIRR:LOAD-ENABLED-P "SCH")) (setq C:SCH nil))
(if (not (TGIRR:LOAD-ENABLED-P "HBD")) (setq C:HBD nil))
(if (not (TGIRR:LOAD-ENABLED-P "JH")) (setq C:JH nil))
(if (not (TGIRR:LOAD-ENABLED-P "SP2PL")) (setq C:SP2PL nil))
(if (not (TGIRR:LOAD-ENABLED-P "DOITEXT")) (setq C:DOITEXT nil))
(if (not (TGIRR:LOAD-ENABLED-P "DOIMTEXT")) (setq C:DOIMTEXT nil))
(if (not (TGIRR:LOAD-ENABLED-P "KHO")) (setq C:KHO nil))
(if (not (TGIRR:LOAD-ENABLED-P "TENBV")) (setq C:TENBV nil))
(if (not (TGIRR:LOAD-ENABLED-P "QLD")) (setq C:QLD nil))
(if (not (TGIRR:LOAD-ENABLED-P "QLDX")) (setq C:QLDX nil))
(if (not (TGIRR:LOAD-ENABLED-P "QLDH")) (setq C:QLDH nil))
(if (not (TGIRR:LOAD-ENABLED-P "FIXLAYOUT")) (setq C:FIXLAYOUT nil))
(if (not (TGIRR:LOAD-ENABLED-P "TGIRRBAR")) (setq C:TGIRRBAR nil))

(princ)
