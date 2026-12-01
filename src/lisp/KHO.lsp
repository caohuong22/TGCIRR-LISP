;;; ==========================================================================
;;; TGIRR CAD LISP - KHUNG TEN BAN VE
;;;
;;; KHO   : Chen khung ten (A4/A3/A2/A1) vao Layout hien hanh. Khung bao +
;;;         khung ten nam trong mot block (TGIRR_TB_<kho>), goc toa do (0,0)
;;;         nen doi kho chi can chay lai KHO.
;;; TENBV : Dien / dong bo thong tin khung ten. Du lieu duoc luu trong
;;;         dictionary TGIRR_PROJECT cua tung ban ve nen mo lai van con.
;;;
;;; Ho tro AutoCAD, ZWCAD va GstarCAD (chi dung entmake + lenh co ban).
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

;; Mot so nen tang khong co san stringp.
(if (null stringp)
  (defun stringp (x) (= (type x) 'STR)))

;;; ----- Du lieu kho giay ----------------------------------------------------
;;; (ten rong cao le-trai le-phai le-tren le-duoi) - don vi mm tren giay.
;;; Le trai rong de dong gay; A4 dung le nho hon cho vua khung ten.
(if (not *TGIRR:TB-SIZES*)
  (setq *TGIRR:TB-SIZES*
    '(("A4" 297.0 210.0 20.0 5.0 5.0 5.0)
      ("A3" 420.0 297.0 25.0 10.0 10.0 10.0)
      ("A2" 594.0 420.0 25.0 10.0 10.0 10.0)
      ("A1" 841.0 594.0 25.0 10.0 10.0 10.0))))

(if (not *TGIRR:TB-LAYER*)    (setq *TGIRR:TB-LAYER* "TG-KHUNG"))
(if (not *TGIRR:TB-STYLE*)    (setq *TGIRR:TB-STYLE* "TG-TITLE"))
(if (not *TGIRR:TB-DICTNAME*) (setq *TGIRR:TB-DICTNAME* "TGIRR_PROJECT"))
(if (not *TGIRR:TB-SIZE*)     (setq *TGIRR:TB-SIZE* "A3"))

;;; ----- Ham phu -------------------------------------------------------------
(defun TGIRR:TB-GETVAR (name / value)
  (setq value (vl-catch-all-apply 'getvar (list name)))
  (if (vl-catch-all-error-p value) nil value))

(defun TGIRR:TB-SETVAR (name value / result)
  (setq result (vl-catch-all-apply 'setvar (list name value)))
  (if (vl-catch-all-error-p result) nil value))

;; Dam bao layer ton tai, dang bat, khong khoa va khong dong bang.
;; Khong dung vl-catch-all-apply voi COMMAND: AutoCAD bao "bad order function: COMMAND".
(defun TGIRR:TB-ENSURE-LAYER (/ record data flags color)
  (if (not (tblsearch "LAYER" *TGIRR:TB-LAYER*))
    (progn
      (if (not (entmake
            (list '(0 . "LAYER") '(100 . "AcDbSymbolTableRecord") '(100 . "AcDbLayerTableRecord")
                  (cons 2 *TGIRR:TB-LAYER*) '(70 . 0) '(62 . 7) '(6 . "Continuous"))))
        (progn
          (command "_.-LAYER" "_New" *TGIRR:TB-LAYER* "")))))
  (setq record (tblobjname "LAYER" *TGIRR:TB-LAYER*))
  (if record
    (progn
      (setq data (entget record))
      ;; 70: bit 1 = dong bang, bit 4 = khoa -> xoa ca hai.
      (setq flags (logand (cdr (assoc 70 data)) 65530))
      (setq data (subst (cons 70 flags) (assoc 70 data) data))
      ;; 62 am = layer dang tat -> doi ve so duong.
      (setq color (cdr (assoc 62 data)))
      (if (and color (< color 0))
        (setq data (subst (cons 62 (abs color)) (assoc 62 data) data)))
      (entmod data)))
  *TGIRR:TB-LAYER*)

(defun TGIRR:TB-ENSURE-STYLE (/ created)
  (if (not (tblsearch "STYLE" *TGIRR:TB-STYLE*))
    (progn
      ;; arial.ttf co du dau tieng Viet; chieu cao 0 = moi TEXT tu dat chieu cao.
      (setq created (entmake
        (list '(0 . "STYLE") '(100 . "AcDbSymbolTableRecord") '(100 . "AcDbTextStyleTableRecord")
              (cons 2 *TGIRR:TB-STYLE*) '(70 . 0) '(40 . 0.0) '(41 . 1.0) '(50 . 0.0)
              '(71 . 0) '(42 . 2.5) '(3 . "arial.ttf") '(4 . ""))))
      (if (not created)
        (progn
          (command "_.-STYLE" *TGIRR:TB-STYLE* "arial.ttf" "0" "1" "0" "N" "N")))))
  *TGIRR:TB-STYLE*)

(defun TGIRR:TB-TODAY (/ value)
  (setq value (vl-catch-all-apply 'menucmd
                (list "M=$(edtime,$(getvar,date),DD/MM/YYYY)")))
  (if (and (not (vl-catch-all-error-p value)) (= (type value) 'STR))
    value
    ""))

;;; ----- Ve trong dinh nghia block -------------------------------------------
(defun TGIRR:TB-LINE (p1 p2)
  (entmake (list '(0 . "LINE")
                 (cons 8 *TGIRR:TB-LAYER*)
                 (cons 10 p1)
                 (cons 11 p2))))

(defun TGIRR:TB-PLINE (points closed / data)
  ;; AutoCAD 2024+ doi hoi day du marker lop con, neu thieu entmake tra nil
  ;; va cac dinh se roi ra ngoai paper space thay vi nam trong block.
  (setq data (list '(0 . "LWPOLYLINE")
                   '(100 . "AcDbEntity")
                   (cons 8 *TGIRR:TB-LAYER*)
                   '(100 . "AcDbPolyline")
                   (cons 90 (length points))
                   (cons 70 (if closed 1 0))))
  (foreach p points
    (setq data (append data (list (cons 10 p)))))
  (entmake data))

(defun TGIRR:TB-TEXT (point height text width-factor)
  (entmake (list '(0 . "TEXT")
                 (cons 8 *TGIRR:TB-LAYER*)
                 (cons 10 point)
                 (cons 40 height)
                 (cons 1 text)
                 (cons 50 0.0)
                 (cons 7 *TGIRR:TB-STYLE*)
                 (cons 41 width-factor)
                 '(72 . 0)
                 (cons 11 point))))

(defun TGIRR:TB-ATTDEF (point height tag prompt value width-factor)
  (entmake (list '(0 . "ATTDEF")
                 (cons 8 *TGIRR:TB-LAYER*)
                 (cons 10 point)
                 (cons 40 height)
                 (cons 1 value)
                 (cons 50 0.0)
                 (cons 7 *TGIRR:TB-STYLE*)
                 (cons 41 width-factor)
                 '(70 . 0)
                 (cons 3 prompt)
                 (cons 2 tag))))

;; Mot o khung ten: nhan nho phia tren, attribute gia tri phia duoi.
(defun TGIRR:TB-CELL (x y w h label tag value value-height width-factor)
  (TGIRR:TB-TEXT (list (+ x 1.5) (+ y (- h 4.0)) 0.0) 2.0 label 1.0)
  (TGIRR:TB-ATTDEF (list (+ x 1.5) (+ y 3.2) 0.0) value-height tag label value width-factor))

;; Khung ten 180x70 dat tai (x0,y0) = goc trai duoi cua khung ten.
(defun TGIRR:TB-DRAW-TITLE (x0 y0 / x1 y1 col-left i w1)
  (setq x1 (+ x0 180.0)
        y1 (+ y0 70.0))
  (TGIRR:TB-PLINE (list (list x0 y0) (list x1 y0) (list x1 y1) (list x0 y1)) T)

  ;; Cot trai 110 / cot phai 70.
  (setq col-left (+ x0 110.0))
  (TGIRR:TB-LINE (list col-left y0) (list col-left y1))

  ;; 5 hang, moi hang 14mm.
  (setq i 1)
  (while (< i 5)
    (TGIRR:TB-LINE (list x0 (+ y0 (* 14.0 i))) (list x1 (+ y0 (* 14.0 i))))
    (setq i (1+ i)))

  ;; Hang duoi cung ben trai chia 3 o: nguoi ve / kiem tra / chu tri.
  (setq w1 (/ 110.0 3.0))
  (TGIRR:TB-LINE (list (+ x0 w1) y0) (list (+ x0 w1) (+ y0 14.0)))
  (TGIRR:TB-LINE (list (+ x0 w1 w1) y0) (list (+ x0 w1 w1) (+ y0 14.0)))

  ;; Cot trai, tu duoi len.
  (TGIRR:TB-CELL x0 y0 w1 14.0 (TGIRR:STR "TB_NGUOI_VE") "NGUOI_VE" "" 2.8 0.8)
  (TGIRR:TB-CELL (+ x0 w1) y0 w1 14.0 (TGIRR:STR "TB_KIEM_TRA") "NGUOI_KT" "" 2.8 0.8)
  (TGIRR:TB-CELL (+ x0 w1 w1) y0 (- 110.0 w1 w1) 14.0 (TGIRR:STR "TB_CHU_TRI") "CHU_TRI" "" 2.8 0.8)
  (TGIRR:TB-CELL x0 (+ y0 14.0) 110.0 14.0 (TGIRR:STR "TB_TEN_BAN_VE") "TEN_BV" "" 3.5 0.9)
  (TGIRR:TB-CELL x0 (+ y0 28.0) 110.0 14.0 (TGIRR:STR "TB_HANG_MUC") "HANG_MUC" "" 3.2 0.9)
  (TGIRR:TB-CELL x0 (+ y0 42.0) 110.0 14.0 (TGIRR:STR "TB_CONG_TRINH") "CONG_TRINH" "" 3.2 0.9)
  (TGIRR:TB-CELL x0 (+ y0 56.0) 110.0 14.0 (TGIRR:STR "TB_DON_VI_THIET_KE") "CONG_TY" "" 3.2 0.9)

  ;; Cot phai, tu duoi len.
  (TGIRR:TB-CELL col-left y0 70.0 14.0 (TGIRR:STR "TB_SO_TO") "SO_TO" "01/01" 3.2 0.9)
  (TGIRR:TB-CELL col-left (+ y0 14.0) 70.0 14.0 (TGIRR:STR "TB_NGAY") "NGAY" "" 3.2 0.9)
  (TGIRR:TB-CELL col-left (+ y0 28.0) 70.0 14.0 (TGIRR:STR "TB_TY_LE") "TYLE" "1:100" 3.2 0.9)
  (TGIRR:TB-CELL col-left (+ y0 42.0) 70.0 14.0 (TGIRR:STR "TB_SO_BAN_VE") "SO_BV" "" 3.2 0.9)
  (TGIRR:TB-CELL col-left (+ y0 56.0) 70.0 14.0 (TGIRR:STR "TB_PHIEN_BAN") "PHIEN_BAN" "01" 3.2 0.9))

;; Block rong (do mot lan tao loi truoc day) khong dung lai duoc: chon ten moi.
(defun TGIRR:TB-BLOCK-EMPTY-P (name / record entity data count)
  (setq record (tblobjname "BLOCK" name))
  (if (not record)
    T
    (progn
      (setq entity (entnext record)
            count 0)
      (while (and entity (setq data (entget entity)) (/= "ENDBLK" (cdr (assoc 0 data))))
        (setq count (1+ count)
              entity (entnext entity)))
      (= count 0))))

(defun TGIRR:TB-BLOCK-NAME (base / name i)
  (setq name base
        i 2)
  (while (and (tblsearch "BLOCK" name) (TGIRR:TB-BLOCK-EMPTY-P name))
    (setq name (strcat base "_V" (itoa i))
          i (1+ i)))
  name)

;; Dinh nghia block TGIRR_TB_<kho> = khung bao trong + khung ten.
(defun TGIRR:TB-BLOCK-DEFINE (name size / spec ok)
  (if (tblsearch "BLOCK" name)
    T
    (progn
      (setq spec (assoc size *TGIRR:TB-SIZES*))
      (if (not spec)
        nil
        (progn
          ;; 70 = 2: block co attribute definition. Phai co du marker
          ;; AcDbEntity/AcDbBlockBegin, neu khong AutoCAD 2025 bo qua BLOCK
          ;; va cac entmake sau do roi ra paper space.
          (setq ok (entmake (list '(0 . "BLOCK")
                                  '(100 . "AcDbEntity")
                                  '(8 . "0")
                                  '(100 . "AcDbBlockBegin")
                                  (cons 2 name)
                                  '(70 . 2)
                                  '(10 0.0 0.0 0.0)
                                  (cons 3 name)
                                  '(1 . ""))))
          (if ok
            (progn
              ;; Khung bao trong (le trai/phai/tren/duoi).
              (TGIRR:TB-PLINE
                (list (list (nth 3 spec) (nth 6 spec))
                      (list (- (nth 1 spec) (nth 4 spec)) (nth 6 spec))
                      (list (- (nth 1 spec) (nth 4 spec)) (- (nth 2 spec) (nth 5 spec)))
                      (list (nth 3 spec) (- (nth 2 spec) (nth 5 spec))))
                T)
              ;; Khung ten goc phai duoi cua khung bao.
              (TGIRR:TB-DRAW-TITLE (- (nth 1 spec) (nth 4 spec) 180.0) (nth 6 spec))
              (entmake '((0 . "ENDBLK") (100 . "AcDbEntity") (8 . "0") (100 . "AcDbBlockEnd")))
              ;; Chi bao thanh cong khi block that su ton tai.
              (if (tblsearch "BLOCK" name) T nil))
            nil))))))

;;; ----- Chen block vao Layout ----------------------------------------------
(defun TGIRR:TB-PREPARE (/ answer)
  (if (= 1 (TGIRR:TB-GETVAR "TILEMODE"))
    (progn
      (setq answer (getstring
        (TGIRR:STR "TB_NKHUNG_TEN_PHAI_NAM_TRONG_LA")))
      (if (or (= answer "") (= (strcase answer) "Y"))
        (progn
          (TGIRR:TB-SETVAR "TILEMODE" 0)
          (TGIRR:TB-SETVAR "CVPORT" 1)
          T)
        nil))
    (progn
      (TGIRR:TB-SETVAR "CVPORT" 1)
      T)))

(defun TGIRR:TB-ASK-SIZE (/ answer)
  (setq answer (getstring (strcat (TGIRR:STR "TB_NKHO_GIAY_A4_A3_A2_A1") *TGIRR:TB-SIZE* ">: ")))
  (if (= answer "")
    (setq answer *TGIRR:TB-SIZE*)
    (setq answer (strcase answer)))
  (if (assoc answer *TGIRR:TB-SIZES*)
    (progn (setq *TGIRR:TB-SIZE* answer) answer)
    (progn (prompt (TGIRR:STR "TB_NKHO_GIAY_KHONG_HOP_LE")) nil)))

(defun TGIRR:TB-INSERTS (all / ss i entity result)
  (setq i 0 result nil)
  (setq ss (ssget "_X" (append (list '(0 . "INSERT") '(2 . "TGIRR_TB_*"))
                               (if all nil (list (cons 410 (TGIRR:TB-GETVAR "CTAB")))))))
  (if ss
    (while (< i (sslength ss))
      (setq result (cons (ssname ss i) result)
            i (1+ i))))
  result)

(defun TGIRR:TB-INSERT (name point / old-clayer old-attreq result entity data)
  (setq old-clayer (TGIRR:TB-GETVAR "CLAYER"))
  (TGIRR:TB-SETVAR "CLAYER" *TGIRR:TB-LAYER*)
  ;; ATTREQ=0: khong hoi gia tri attribute, tao attrib voi gia tri mac dinh.
  (setq old-attreq (TGIRR:TB-GETVAR "ATTREQ"))
  (if old-attreq (TGIRR:TB-SETVAR "ATTREQ" 0))
  (setq result (command "_.-INSERT" name point 1.0 1.0 0.0))
  (if old-attreq (TGIRR:TB-SETVAR "ATTREQ" old-attreq))
  (if old-clayer (TGIRR:TB-SETVAR "CLAYER" old-clayer))
  ;; Chi coi la thanh cong khi entlast dung la block vua chen.
  (setq entity (if (vl-catch-all-error-p result) nil (entlast)))
  (setq data (if entity (entget entity)))
  (if (and data
           (= "INSERT" (cdr (assoc 0 data)))
           (= (strcase name) (strcase (cdr (assoc 2 data)))))
    entity
    nil))

;;; ----- Doc / ghi attribute -------------------------------------------------
(defun TGIRR:TB-VALUES (insert / entity data result)
  (setq entity (entnext insert))
  (while (and entity (setq data (entget entity)) (= "ATTRIB" (cdr (assoc 0 data))))
    (setq result (cons (cons (cdr (assoc 2 data)) (cdr (assoc 1 data))) result))
    (setq entity (entnext entity)))
  result)

(defun TGIRR:TB-ATTR-READ (insert tag / entity data value)
  (setq entity (entnext insert))
  (while (and entity (setq data (entget entity)) (= "ATTRIB" (cdr (assoc 0 data))))
    (if (= tag (cdr (assoc 2 data)))
      (setq value (cdr (assoc 1 data))))
    (setq entity (entnext entity)))
  value)

(defun TGIRR:TB-ATTR-PUT (insert tag value / entity data)
  (setq entity (entnext insert))
  (while (and entity (setq data (entget entity)) (= "ATTRIB" (cdr (assoc 0 data))))
    (if (= tag (cdr (assoc 2 data)))
      (progn
        (entmod (subst (cons 1 value) (assoc 1 data) data))
        (entupd entity)))
    (setq entity (entnext entity))))

;;; ----- Luu thong tin theo tung ban ve -------------------------------------
(defun TGIRR:TB-DICT (create / dictionary)
  (setq dictionary (cdr (assoc -1 (dictsearch (namedobjdict) *TGIRR:TB-DICTNAME*))))
  (if (and (not dictionary) create)
    (progn
      (setq dictionary (entmakex '((0 . "DICTIONARY") (100 . "AcDbDictionary"))))
      (if dictionary
        (dictadd (namedobjdict) *TGIRR:TB-DICTNAME* dictionary))))
  dictionary)

(defun TGIRR:TB-DATA-GET (tag / dictionary record entity data)
  (setq dictionary (TGIRR:TB-DICT nil))
  (if dictionary
    (progn
      (setq record (dictsearch dictionary tag))
      (if record
        (progn
          (setq entity (cdr (assoc -1 record)))
          (setq data (if entity (entget entity)))
          (if data (cdr (assoc 1 data))))))))

(defun TGIRR:TB-DATA-PUT (tag value / dictionary record xrecord)
  (setq dictionary (TGIRR:TB-DICT T))
  (if dictionary
    (progn
      ;; entmod tren XRECORD khong on dinh o moi CAD: go roi them lai.
      (if (dictsearch dictionary tag) (dictremove dictionary tag))
      (setq xrecord (entmakex (list '(0 . "XRECORD") '(100 . "AcDbXrecord") (cons 1 value))))
      (if xrecord (dictadd dictionary tag xrecord))))
  value)

;;; ----- Danh sach truong cua khung ten --------------------------------------
(defun TGIRR:TB-FIELDS ()
  (list
    (list "CONG_TY"     (TGIRR:STR "TB_DON_VI_THIET_KE_2") "")
    (list "CONG_TRINH"  (TGIRR:STR "TB_CONG_TRINH_2")      "")
    (list "HANG_MUC"    (TGIRR:STR "TB_HANG_MUC_2")        "")
    (list "TEN_BV"      (TGIRR:STR "TB_TEN_BAN_VE_2")      "")
    (list "SO_BV"       (TGIRR:STR "TB_SO_BAN_VE_2")       "")
    (list "TYLE"        (TGIRR:STR "TB_TY_LE_2")           "1:100")
    (list "NGAY"        (TGIRR:STR "TB_NGAY_2")            "")
    (list "PHIEN_BAN"   (TGIRR:STR "TB_PHIEN_BAN_2")       "01")
    (list "NGUOI_VE"    (TGIRR:STR "TB_NGUOI_VE_2")        "")
    (list "NGUOI_KT"    (TGIRR:STR "TB_KIEM_TRA_2")        "")
    (list "CHU_TRI"     (TGIRR:STR "TB_CHU_TRI_2")         "")
    (list "SO_TO"       (TGIRR:STR "TB_SO_TO_2")           "01/01")))

(defun TGIRR:TB-ASK (label default / hint answer)
  (setq hint (if (and default (/= default "")) (strcat " <" default ">") ""))
  (setq answer (getstring T (strcat "\n" label hint ": ")))
  (if (= answer "") (if default default "") answer))

;;; ==========================================================================
;;; KHO - chen khung ten
;;;
;;; Uu tien khung mau dong goi TGIRR_TB_A2.dwg (khung TRONG: chi con net
;;; khung/grid, khong logo, khong chu, khong attribute). Kich thuoc da chuan
;;; hoa ve goc (0,0): rong 463.162 x cao 327.489 (do tu file mau).
;;; Khi chen: k = (paperW - 20) / 463.162 (le ngang 10mm), canh giua theo
;;; chieu doc. Nguoi dung tu them text/noi dung vao cac o.
;;; Khong tim thay file mau thi quay ve khung don gian ve bang entmake.
;;; ==========================================================================
(defun TGIRR:TB-ASSET-PATH (/ dirs dir sub candidate path)
  (setq dirs (list
    (if (boundp 'TGIRR:LISP-DIR) TGIRR:LISP-DIR)
    (if (boundp '*TGIRR:ZW-ROOT*) *TGIRR:ZW-ROOT*)
    (if (boundp '*TGIRR:G-ROOT*) *TGIRR:G-ROOT*)))
  (foreach dir dirs
    (if (and (not path) dir (= (type dir) 'STR) (> (strlen dir) 0))
      (foreach sub (list "" "\\Lisp" "\\Contents\\Lisp")
        (if (not path)
          (progn
            (setq candidate (strcat (vl-string-right-trim "\\" dir) sub "\\TGIRR_TB_A2.dwg"))
            (if (findfile candidate) (setq path candidate)))))))
  (if (not path) (setq path (findfile "TGIRR_TB_A2.dwg")))
  path)

(defun TGIRR:TB-INSERT-TEMPLATE (path size / spec k point old-clayer previous entity data)
  (setq spec (assoc size *TGIRR:TB-SIZES*))
  (if (not spec)
    nil
    (progn
      (setq k (/ (- (nth 1 spec) 20.0) 463.162))
      (setq point (list 10.0
                        (/ (- (nth 2 spec) (* 327.489 k)) 2.0)
                        0.0))
      (setq old-clayer (TGIRR:TB-GETVAR "CLAYER"))
      (TGIRR:TB-SETVAR "CLAYER" *TGIRR:TB-LAYER*)
      (setq previous (entlast))
      (command "_.-INSERT" path (trans point 0 1) k k 0.0)
      (if old-clayer (TGIRR:TB-SETVAR "CLAYER" old-clayer))
      (setq entity (entlast))
      (setq data (if entity (entget entity)))
      (if (and data (not (equal entity previous))
               (= "INSERT" (cdr (assoc 0 data)))
               (= "TGIRR_TB_A2" (strcase (cdr (assoc 2 data)))))
        (progn
          ;; INSERT also applies the DWG unit conversion (the supplied template
          ;; says inches). The dimensions above are already in paper mm, so set
          ;; the final block scales explicitly, independent of INSUNITS.
          (setq data (subst (cons 41 k) (assoc 41 data) data))
          (setq data (subst (cons 42 k) (assoc 42 data) data))
          (setq data (subst (cons 43 k) (assoc 43 data) data))
          (if (entmod data)
            (progn (entupd entity) entity)
            (progn (entdel entity) nil)))
        nil))))

(defun TGIRR:TB-MEDIA-MATCH (names w h / target n key integer-key old-dimzin)
  ;; RTOS respects DIMZIN even with an explicit precision. Canonical media
  ;; names normally contain two decimal places regardless of drawing settings.
  (setq old-dimzin (TGIRR:TB-GETVAR "DIMZIN"))
  (TGIRR:TB-SETVAR "DIMZIN" 0)
  (setq key (strcat (rtos w 2 2) "_X_" (rtos h 2 2))
        integer-key (strcat (rtos w 2 0) "_X_" (rtos h 2 0)))
  (if old-dimzin (TGIRR:TB-SETVAR "DIMZIN" old-dimzin))
  (foreach n names
    (if (and (not target) n (= (type n) 'STR)
             (vl-string-search key (vl-string-translate " " "_" (strcase n))))
      (setq target n)))
  (if (not target)
    (foreach n names
      (if (and (not target) n (= (type n) 'STR)
               (vl-string-search integer-key (vl-string-translate " " "_" (strcase n))))
        (setq target n))))
  target)

;; Return T only if every required page-setup operation succeeds. In particular,
;; Core Console and some CAD hosts do not expose an ActiveDocument through COM.
(defun TGIRR:TB-PAGESETUP (size / spec app doc lay names media result ok operation)
  (setq spec (assoc size *TGIRR:TB-SIZES*) ok T)
  (if (not spec) (setq ok nil))
  (if ok
    (progn
      (setq app (vl-catch-all-apply 'vlax-get-acad-object '()))
      (if (or (vl-catch-all-error-p app) (not app)) (setq ok nil))))
  (if ok
    (progn
      (setq doc (vl-catch-all-apply 'vla-get-ActiveDocument (list app)))
      (if (or (vl-catch-all-error-p doc) (not doc)) (setq ok nil))))
  (if ok
    (progn
      (setq lay (vl-catch-all-apply 'vla-get-ActiveLayout (list doc)))
      (if (or (vl-catch-all-error-p lay) (not lay)) (setq ok nil))))
  (if ok
    (progn
      ;; Some compatible CAD hosts omit this optional refresh method.
      (vl-catch-all-apply 'vla-RefreshPlotDeviceInfo (list lay))))
  (if ok
    (progn
      (setq names (vl-catch-all-apply 'vla-GetCanonicalMediaNames (list lay)))
      (if (vl-catch-all-error-p names)
        (setq ok nil)
        (progn
          (setq names (vl-catch-all-apply 'vlax-variant-value (list names)))
          (if (vl-catch-all-error-p names)
            (setq ok nil)
            (progn
              (setq names (vl-catch-all-apply 'vlax-safearray->list (list names)))
              (if (vl-catch-all-error-p names) (setq ok nil))))))))
  (if ok
    (progn
      (setq media (TGIRR:TB-MEDIA-MATCH names (nth 1 spec) (nth 2 spec)))
      (if (not media) (setq ok nil))))
  (if ok
    (foreach operation (list (list 'vla-put-PaperUnits 1)
                             (list 'vla-put-CanonicalMediaName media)
                             ;; ActiveX AcPlotType: acLayout=5; AcPlotScale: ac1_1=16.
                             (list 'vla-put-PlotType 5)
                             (list 'vla-put-UseStandardScale :vlax-true)
                             (list 'vla-put-StandardScale 16)
                             (list 'vla-put-PlotRotation 0))
      (setq result (vl-catch-all-apply (car operation) (list lay (cadr operation))))
      (if (vl-catch-all-error-p result) (setq ok nil))))
  ok)

(defun TGIRR:TB-REPORT-PAGESETUP (size)
  (if (TGIRR:TB-PAGESETUP size)
    (prompt (strcat (TGIRR:STR "TB_NDA_DAT_KHO_IN") size
                    (TGIRR:STR "TB_PAGESETUP_SUCCESS")))
    (prompt (TGIRR:STR "TB_PAGESETUP_FAILED"))))

;; Khung don gian (du phong khi thieu file TGIRR_TB_A2.dwg).
(defun TGIRR:TB-INSERT-SIMPLE (size / name existing replace answer keep point insert entity pair)
  (setq name (TGIRR:TB-BLOCK-NAME (strcat "TGIRR_TB_" size)))
  (setq existing (TGIRR:TB-INSERTS nil))
  (setq replace nil
        keep nil)
  (if existing
    (progn
      (setq answer (getstring
        (TGIRR:STR "TB_NLAYOUT_DA_CO_KHUNG_TEN_THAY")))
      (if (or (= answer "") (= (strcase answer) "Y"))
        (progn
          (setq replace T)
          (setq keep (TGIRR:TB-VALUES (car existing)))))))
  (if (or (not existing) replace)
    (progn
      (if (not (TGIRR:TB-BLOCK-DEFINE name size))
        (prompt (strcat (TGIRR:STR "TB_NKHONG_TAO_DUOC_BLOCK") name "."))
        (progn
          (setq point (list 0.0 0.0 0.0))
          (setq insert (TGIRR:TB-INSERT name point))
          (if insert
            (progn
              (foreach pair keep (TGIRR:TB-ATTR-PUT insert (car pair) (cdr pair)))
              (foreach entity existing (entdel entity))
              (TGIRR:TB-REPORT-PAGESETUP size))
            (prompt (strcat (TGIRR:STR "TB_NKHONG_CHEN_DUOC_BLOCK") name "."))))))
    (prompt (TGIRR:STR "TB_NGIU_NGUYEN_KHUNG_TEN_HIEN_C")))
  (princ))

(defun TGIRR:TB-INSERT-COMMAND (/ size path existing replace answer insert entity)
  (if (not (TGIRR:TB-PREPARE))
    (prompt (TGIRR:STR "TB_NDA_HUY_KHUNG_TEN_CHI_DAT_DU"))
    (progn
      (TGIRR:TB-ENSURE-LAYER)
      (TGIRR:TB-ENSURE-STYLE)
      (setq size (TGIRR:TB-ASK-SIZE))
      (if size
        (progn
          (setq path (TGIRR:TB-ASSET-PATH))
          (if path
            (progn
              (setq existing (TGIRR:TB-INSERTS nil)
                    replace nil)
              (if existing
                (progn
                  (setq answer (getstring
                    (TGIRR:STR "TB_NLAYOUT_DA_CO_KHUNG_THAY_THE")))
                  (if (or (= answer "") (= (strcase answer) "Y"))
                    (progn
                      (setq replace T)))))
              (if (or (not existing) replace)
                (progn
                  (setq insert (TGIRR:TB-INSERT-TEMPLATE path size))
                  (if insert
                    (progn
                      (foreach entity existing (entdel entity))
                      (prompt (strcat (TGIRR:STR "TB_NDA_CHEN_KHUNG_TRONG") size "."))
                      (TGIRR:TB-REPORT-PAGESETUP size))
                    (prompt (TGIRR:STR "TB_NKHONG_CHEN_DUOC_KHUNG_KIEM_"))))
                (prompt (TGIRR:STR "TB_NGIU_NGUYEN_KHUNG_HIEN_CO"))))
            (TGIRR:TB-INSERT-SIMPLE size))))
      (princ))))

;;; ----- Chon khung co san va dat Plot Window --------------------------------
;; Bounding box cua block / duong bao kin la WCS. Window su dung he toa do
;; man hinh (DCS), nen chuyen ca bon goc, sau do tinh lai min/max.
(defun TGIRR:TB-WINDOW-BOUNDS (entity / data kind obj result lo hi corners p xs ys)
  (setq data (entget entity) kind (cdr (assoc 0 data)))
  (if (and (or (= kind "INSERT")
               (and (member kind '("LWPOLYLINE" "POLYLINE"))
                    (= 1 (logand 1 (cdr (assoc 70 data))))))
           (= (strcase (cdr (assoc 410 data))) (strcase (getvar "CTAB"))))
    (progn
      (setq obj (vl-catch-all-apply 'vlax-ename->vla-object (list entity)))
      (if (not (vl-catch-all-error-p obj))
        (progn
          (setq result (vl-catch-all-apply 'vla-GetBoundingBox (list obj 'lo 'hi)))
          (if (not (vl-catch-all-error-p result))
            (progn
              (setq lo (vlax-safearray->list lo) hi (vlax-safearray->list hi))
              (setq corners (list lo hi
                                  (list (car lo) (cadr hi) (caddr lo))
                                  (list (car hi) (cadr lo) (caddr hi))))
              (foreach p corners
                (setq p (trans p 0 2) xs (cons (car p) xs) ys (cons (cadr p) ys)))
              (setq lo (list (apply 'min xs) (apply 'min ys))
                    hi (list (apply 'max xs) (apply 'max ys)))
              (if (and (> (- (car hi) (car lo)) 1e-9)
                       (> (- (cadr hi) (cadr lo)) 1e-9))
                (list lo hi)))))))))

(defun TGIRR:TB-POINT2-ARRAY (point / array)
  (setq array (vlax-make-safearray vlax-vbDouble '(0 . 1)))
  (vlax-safearray-fill array point))

;; Khong doi thiet bi/kho giay; Plot Window + Fit + Center chi dat cho tab nay.
(defun TGIRR:TB-APPLY-WINDOW (bounds / app doc lay result ok op)
  (setq ok T app (vl-catch-all-apply 'vlax-get-acad-object '()))
  (if (or (not app) (vl-catch-all-error-p app)) (setq ok nil))
  (if ok (progn
    (setq doc (vl-catch-all-apply 'vla-get-ActiveDocument (list app)))
    (if (or (not doc) (vl-catch-all-error-p doc)) (setq ok nil))))
  (if ok (progn
    (setq lay (vl-catch-all-apply 'vla-get-ActiveLayout (list doc)))
    (if (or (not lay) (vl-catch-all-error-p lay)) (setq ok nil))))
  (if ok (progn
    (setq result (vl-catch-all-apply 'vla-SetWindowToPlot
       (list lay (TGIRR:TB-POINT2-ARRAY (car bounds)) (TGIRR:TB-POINT2-ARRAY (cadr bounds)))))
    (if (vl-catch-all-error-p result) (setq ok nil))))
  (if ok
    (foreach op (list (list 'vla-put-PlotType 4)
                      (list 'vla-put-UseStandardScale :vlax-true)
                      (list 'vla-put-StandardScale 0)
                      (list 'vla-put-CenterPlot :vlax-true))
      (if ok (progn
        (setq result (vl-catch-all-apply (car op) (list lay (cadr op))))
        (if (vl-catch-all-error-p result) (setq ok nil))))))
  (if (and (not ok) result (vl-catch-all-error-p result))
    (prompt (strcat "\n[TGIRR] " (vl-catch-all-error-message result))))
  ok)

(defun c:KHOWIN (/ picked bounds)
  (cond
    ((and (= 0 (getvar "TILEMODE")) (/= 1 (getvar "CVPORT")))
      (prompt (TGIRR:STR "TB_WINDOW_PAPERSPACE")))
    ((setq picked (entsel (TGIRR:STR "TB_WINDOW_PICK")))
      (setq bounds (TGIRR:TB-WINDOW-BOUNDS (car picked)))
      (if (not bounds)
        (prompt (TGIRR:STR "TB_WINDOW_INVALID"))
        (if (TGIRR:TB-APPLY-WINDOW bounds)
          (prompt (TGIRR:STR "TB_WINDOW_SUCCESS"))
          (prompt (TGIRR:STR "TB_WINDOW_FAILED")))))
    (T (prompt (TGIRR:STR "TB_NDA_HUY"))))
  (princ))

(defun c:KHO (/ choice)
  (initget "Chon Chen")
  (setq choice (getkword (TGIRR:STR "TB_WINDOW_MODE")))
  (if (= choice "Chen") (TGIRR:TB-INSERT-COMMAND) (c:KHOWIN))
  (princ))

;;; ==========================================================================
;;; TENBV - dien / dong bo thong tin khung ten
;;; ==========================================================================
(defun c:TENBV (/ answer all inserts field tag label default current value values count entity has-attr)
  (if (not (TGIRR:TB-PREPARE))
    (prompt (TGIRR:STR "TB_NDA_HUY"))
    (progn
      (setq answer (getstring (TGIRR:STR "TB_NAP_DUNG_CHO_T_AT_CA_LAYOUT_")))
      (setq all (= (strcase answer) "T"))
      (setq inserts (TGIRR:TB-INSERTS all))
      (setq has-attr nil)
      (foreach entity inserts
        (if (TGIRR:TB-VALUES entity) (setq has-attr T)))
      (cond
        ((not inserts)
         (prompt (TGIRR:STR "TB_NCHUA_CO_KHUNG_TEN_TREN_BAN_")))
        ((not has-attr)
         (prompt (TGIRR:STR "TB_NKHUNG_MAU_KHONG_CO_ATTRIBUT")))
        (T
          (foreach field (TGIRR:TB-FIELDS)
            (setq tag (nth 0 field)
                  label (nth 1 field)
                  default (nth 2 field))
            (setq current (TGIRR:TB-DATA-GET tag))
            (if (not current) (setq current (TGIRR:TB-ATTR-READ (car inserts) tag)))
            (if (not current) (setq current default))
            (if (and (= tag "NGAY") (= current "")) (setq current (TGIRR:TB-TODAY)))
            (setq value (TGIRR:TB-ASK label current))
            (TGIRR:TB-DATA-PUT tag value)
            (setq values (cons (cons tag value) values)))
          (setq count 0)
          (foreach entity inserts
            (foreach pair values
              (TGIRR:TB-ATTR-PUT entity (car pair) (cdr pair)))
            (setq count (1+ count)))
          (prompt (strcat (TGIRR:STR "TB_NDA_CAP_NHAT") (itoa count) (TGIRR:STR "TB_KHUNG_TEN")))))
      (princ))))

(prompt (TGIRR:STR "TB_NTGIRR_DA_NAP_KHO_KHUNG_TEN_"))
(princ)
