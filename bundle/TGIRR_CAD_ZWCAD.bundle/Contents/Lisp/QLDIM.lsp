;;; ==========================================================================
;;; TGIRR CAD LISP - QUAN LY DIM CUA TGIRR
;;;
;;; QLD  : bang quan ly dim do lenh TDL tao ra (layer TG-DIM, XData TGIRR_DIM).
;;;        Xem so luong theo tung tuyen, chon het, bat/tat layer, chay lai dim,
;;;        xoa dim cua mot tuyen, xoa dim mo coi, xoa tat ca.
;;; QLDX : xoa nhanh toan bo dim cua TGIRR trong ban ve.
;;; QLDH : bat/tat layer TG-DIM.
;;;
;;; Chi dung entget/ssget/command co ban -> chay tren AutoCAD, ZWCAD, GstarCAD,
;;; khong phu thuoc .NET.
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

(if (null stringp)
  (defun stringp (x) (= (type x) 'STR)))

(defun QLD:APP ()   "TGIRR_DIM")
(defun QLD:LAYER () "TG-DIM")

;; entget voi loc app tra ve: (-3 ("TGIRR_DIM" (1000 . "<handle>") (1071 . so doan)))
;; -> tra ve danh sach cap (1000 . handle) (1071 . i)
(defun QLD:XDATA (ent / data)
  (setq data (vl-catch-all-apply 'entget (list ent (list (QLD:APP)))))
  (if (vl-catch-all-error-p data) nil
    (progn
      (setq data (assoc -3 data))
      (if data (cdr (car (cdr data))) nil))))

(defun QLD:ROUTE (ent / pairs)
  (setq pairs (QLD:XDATA ent))
  (if pairs (cdr (assoc 1000 pairs)) nil))

;; Tat ca dim do TGIRR tao (khong loc theo layer de van thay khi doi layer).
(defun QLD:ALL (/ ss i ent items)
  (setq ss (ssget "_X" '((0 . "DIMENSION")))
        i 0
        items nil)
  (if ss
    (while (< i (sslength ss))
      (setq ent (ssname ss i))
      (if (QLD:XDATA ent) (setq items (cons ent items)))
      (setq i (1+ i))))
  (reverse items))

;; Dim mo coi: tuyen nguon da bi xoa (handle khong con).
(defun QLD:ORPHANS (items / result ent handle)
  (foreach ent items
    (setq handle (QLD:ROUTE ent))
    (if (and handle (not (handent handle))) (setq result (cons ent result))))
  (reverse result))

;; Ghep dim theo tuyen: ((handle dim1 dim2 ...) ...)
(defun QLD:GROUPS (items / result ent handle pair)
  (foreach ent items
    (setq handle (QLD:ROUTE ent))
    (if handle
      (progn
        (setq pair (assoc handle result))
        (if pair
          (setq result (subst (cons handle (cons ent (cdr pair))) pair result))
          (setq result (cons (list handle ent) result))))))
  (reverse result))

;; Tong so do cua dim thang hang / day cung (bo qua dim ban kinh).
(defun QLD:TOTAL (ents / total ent data value kind)
  (setq total 0.0)
  (foreach ent ents
    (setq data (entget ent)
          value (cdr (assoc 42 data))
          kind (cdr (assoc 70 data)))
    (if (and value (numberp value)
             (member (logand (if kind kind 0) 15) '(0 1)))
      (setq total (+ total value))))
  total)

(defun QLD:SELSET (ents / ss)
  (setq ss (ssadd))
  (foreach ent ents (ssadd ent ss))
  ss)

(defun QLD:LAYER-OFF-P (/ data)
  (setq data (tblsearch "LAYER" (QLD:LAYER)))
  (if data (< (cdr (assoc 62 data)) 0) nil))

(defun QLD:LAYER-TOGGLE (/ off result)
  (if (not (tblsearch "LAYER" (QLD:LAYER)))
    (prompt (strcat (TGIRR:STR "QLD_NCHUA_CO_LAYER") (QLD:LAYER) (TGIRR:STR "QLD_CHAY_TDL_DE_TAO_DIM_TRUOC")))
    (progn
      (setq off (QLD:LAYER-OFF-P))
      (setq result
        (vl-catch-all-apply
          '(lambda ()
             (if off
               (command "_.-LAYER" "_ON" (QLD:LAYER) "")
               (command "_.-LAYER" "_OFF" (QLD:LAYER) "")))))
      (if (vl-catch-all-error-p result)
        (prompt (strcat (TGIRR:STR "QLD_NKHONG_DOI_DUOC_TRANG_THAI_L") (QLD:LAYER) "."))
        (prompt (strcat "\nLayer " (QLD:LAYER) (if off (TGIRR:STR "QLD_DA_BAT") (TGIRR:STR "QLD_DA_TAT"))))))))

(defun QLD:ERASE (ents / count)
  (setq count 0)
  (foreach ent ents
    (if (entget ent)
      (progn (entdel ent) (setq count (1+ count)))))
  (sssetfirst nil nil)
  (prompt (strcat (TGIRR:STR "QLD_NDA_XOA") (itoa count) (TGIRR:STR "QLD_DIM_CUA_TGIRR")))
  count)

(defun QLD:REPORT (/ items groups pair)
  (setq items (QLD:ALL))
  (if (not items)
    (prompt (TGIRR:STR "QLD_NCHUA_CO_DIM_NAO_CUA_TGIRR_T"))
    (progn
      (setq groups (QLD:GROUPS items))
      (prompt (strcat "\n=== DIM TGIRR: " (itoa (length items)) " dim / "
                     (itoa (length groups)) (TGIRR:STR "QLD_TUYEN_TONG_SO_DO")
                     (rtos (QLD:TOTAL items) 2 2) " ==="))
      (foreach pair groups
        (prompt (strcat (TGIRR:STR "QLD_N_TUYEN") (car pair) ": "
                       (itoa (length (cdr pair))) " dim"
                       (if (handent (car pair)) "" (TGIRR:STR "QLD_TUYEN_DA_BI_XOA")))))))
  items)

;; Chon mot dim -> handle tuyen; chon tuyen -> handle cua tuyen.
(defun QLD:PICK-ROUTE (/ sel ent handle)
  (prompt (TGIRR:STR "QLD_NCHON_MOT_DIM_HOAC_TUYEN_CUA"))
  (setq sel (entsel))
  (if sel
    (progn
      (setq ent (car sel))
      (if (= "DIMENSION" (cdr (assoc 0 (entget ent))))
        (setq handle (QLD:ROUTE ent))
        (setq handle (cdr (assoc 5 (entget ent)))))))
  handle)

;; Chay lai TDL cho tuyen cua dim duoc chon (TDL nhan tap chon truoc).
(defun QLD:REDIM (/ handle ent)
  (setq handle (QLD:PICK-ROUTE))
  (if (not handle)
    (prompt (TGIRR:STR "QLD_NKHONG_XAC_DINH_DUOC_TUYEN"))
    (progn
      (setq ent (handent handle))
      (if (not ent)
        (prompt (strcat (TGIRR:STR "QLD_NTUYEN") handle (TGIRR:STR "QLD_DA_BI_XOA_CHON_O_DE_DON_DIM_")))
        (progn
          (sssetfirst nil (QLD:SELSET (list ent)))
          (prompt (strcat (TGIRR:STR "QLD_NCHAY_LAI_TDL_CHO_TUYEN") handle "..."))
          (command "_.TGIRRTDL")
          (sssetfirst nil nil))))))

(defun c:QLD (/ items orphans answer handle groups pair)
  (setq items (QLD:REPORT)
        orphans (QLD:ORPHANS items))
  (if items
    (progn
      (if orphans
        (prompt (strcat "\n[!] " (itoa (length orphans))
                       (TGIRR:STR "QLD_DIM_MO_COI_TUYEN_DA_BI_XOA_C"))))
      (initget "List Chon An Redim Xoatuyen Orphan Xoahet")
      (setq answer
        (getkword
          (strcat (TGIRR:STR "QLD_N_L_IET_KE_C_HON_HET_A_N_HIE") (QLD:LAYER)
                  (TGIRR:STR "QLD_R_E_DIM_TUYEN_X_OA_DIM_CUA_T")
                  (TGIRR:STR "QLD_D_XOA_TAT_CA_ENTER_THOI"))))
      (setq groups (QLD:GROUPS items))
      (cond
        ((= answer "List")
         (foreach pair groups
           (prompt (strcat "\n  " (car pair) ": "
                          (itoa (length (cdr pair))) (TGIRR:STR "QLD_DIM_TONG")
                          (rtos (QLD:TOTAL (cdr pair)) 2 2)
                          (if (handent (car pair)) "" (TGIRR:STR "QLD_DA_XOA"))))))
        ((= answer "Chon")
         (sssetfirst nil (QLD:SELSET items))
         (prompt (strcat (TGIRR:STR "QLD_NDA_CHON") (itoa (length items)) (TGIRR:STR "QLD_DIM_CUA_TGIRR"))))
        ((= answer "An")
         (QLD:LAYER-TOGGLE))
        ((= answer "Redim")
         (QLD:REDIM))
        ((= answer "Xoatuyen")
         (setq handle (QLD:PICK-ROUTE))
         (if handle
           (progn
             (setq pair (assoc handle groups))
             (if pair
               (QLD:ERASE (cdr pair))
               (prompt (TGIRR:STR "QLD_NTUYEN_HANDLE_NAY_KHONG_CO_D"))))))
        ((= answer "Orphan")
         (if orphans
           (QLD:ERASE orphans)
           (prompt (TGIRR:STR "QLD_NKHONG_CO_DIM_MO_COI"))))
        ((= answer "Xoahet")
         (if (= (strcase (getstring T (strcat (TGIRR:STR "QLD_NXOA_TAT_CA") (itoa (length items))
                                              (TGIRR:STR "QLD_DIM_CUA_TGIRR_Y_N_N")))) "Y")
           (QLD:ERASE items)
           (prompt (TGIRR:STR "QLD_NDA_GIU_NGUYEN"))))))
    (princ))
  (princ))

(defun c:QLDX (/ items answer)
  (setq items (QLD:ALL))
  (if (not items)
    (prompt (TGIRR:STR "QLD_NCHUA_CO_DIM_NAO_CUA_TGIRR_D"))
    (progn
      (setq answer (getstring T (strcat (TGIRR:STR "QLD_NXOA_TAT_CA") (itoa (length items))
                                        (TGIRR:STR "QLD_DIM_CUA_TGIRR_Y_N_N"))))
      (if (= (strcase answer) "Y")
        (QLD:ERASE items)
        (prompt (TGIRR:STR "QLD_NDA_GIU_NGUYEN")))))
  (princ))

(defun c:QLDH ()
  (QLD:LAYER-TOGGLE)
  (princ))

(prompt (TGIRR:STR "QLD_NTGIRR_DA_NAP_QLD_QUAN_LY_DI"))
(princ)
