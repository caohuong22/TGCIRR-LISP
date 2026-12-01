;;; =============================================================
;;; TGIRR CAD LISP - BO CONG CU LOC VA CHON DOI TUONG THEO MAU
;;; 1. SBS       : Chon doi tuong cung loai/mau trong Polyline bound (hoac toan ban ve neu khong chon bound)
;;; 2. SBSE / SBE / SE: Chon doi tuong trung khop chinh xac theo mau (Text, Block, Hatch, Dim...)
;;; 3. SCH / SH  : Chon nhanh tat ca Hatch cung Mau sac va Pattern theo mau (khong can bound)
;;; Ho tro 100% tuong thich: AutoCAD, ZWCAD, GstarCAD
;;; =============================================================
(vl-load-com)

;; Bao ve neu TGIRRSTRINGS.lsp chua duoc nap (tim ca trong thu muc chua SBS.lsp)
(defun tgirr:ensure-strings (/ f dir)
  (if (or (not (boundp '*TGIRR:STRINGS*)) (null *TGIRR:STRINGS*))
    (progn
      (setq f (vl-catch-all-apply 'findfile (list "TGIRRSTRINGS.lsp")))
      (if (or (vl-catch-all-error-p f) (null f))
        (progn
          (setq dir (vl-catch-all-apply 'findfile (list "SBS.lsp")))
          (if (and (not (vl-catch-all-error-p dir)) dir)
            (setq f (vl-catch-all-apply 'findfile
                      (list (strcat (vl-filename-directory dir) "\\TGIRRSTRINGS.lsp")))))))
      (if (and f (not (vl-catch-all-error-p f)))
        (vl-catch-all-apply 'load (list f))))))

(tgirr:ensure-strings)
(if (not TGIRR:STR)
  (defun TGIRR:STR (key / pair)
    (tgirr:ensure-strings)
    (if (and (boundp '*TGIRR:STRINGS*) *TGIRR:STRINGS* (setq pair (assoc key *TGIRR:STRINGS*)))
      (cdr pair)
      key)))

;; Escape ky tu wildcard cho bo loc wcmatch / ssget (khong anh huong chuoi thuong)
(defun tgirr:escape-wcmatch (str / len i ch out)
  (if (and str (= (type str) 'STR))
    (progn
      (setq len (strlen str) i 1 out "")
      (while (<= i len)
        (setq ch (substr str i 1))
        (if (vl-string-search ch "`#@*?~[],")
          (setq out (strcat out "`" ch))
          (setq out (strcat out ch)))
        (setq i (1+ i)))
      out)
    ""))

;; Chuyen diem OCS sang WCS 2D (an toan cho LWPOLYLINE/CIRCLE/ARC/TEXT/INSERT co 210 != (0 0 1))
(defun tgirr:ocs->wcs-2d (pt ent / wpt)
  (if (and pt (listp pt) (numberp (car pt)) (numberp (cadr pt)))
    (progn
      (setq wpt (vl-catch-all-apply 'trans
                  (list (list (car pt) (cadr pt) (if (numberp (caddr pt)) (caddr pt) 0.0))
                        ent 0)))
      (if (and (not (vl-catch-all-error-p wpt)) (listp wpt))
        (list (car wpt) (cadr wpt))
        (list (car pt) (cadr pt))))
    nil))

;; Lay thong tin Layer tu bang symbol (uu tien entget tblobjname de doc ca TrueColor 420)
(defun tgirr:get-layer-data (lay / obj ed)
  (if (and lay (/= lay ""))
    (progn
      (setq obj (vl-catch-all-apply 'tblobjname (list "LAYER" lay)))
      (if (and (not (vl-catch-all-error-p obj)) obj (setq ed (entget obj)))
        ed
        (tblsearch "LAYER" lay)))
    nil))

;; Ham lay thong tin mau thuc te (ho tro ACI, TrueColor 420, ByLayer, ByBlock)
(defun tgirr:get-color (ent / ed col62 col420 lay layEnt layCol layCol420)
  (setq ed (entget ent))
  (setq col62  (cdr (assoc 62 ed)))
  (setq col420 (cdr (assoc 420 ed)))
  (setq lay    (cdr (assoc 8 ed)))
  (cond
    ;; Neu doi tuong co TrueColor truc tiep (DXF 420)
    (col420 (list 420 col420 (if col62 (abs col62) 256)))
    ;; ByBlock (DXF 62 = 0)
    ((and col62 (= col62 0)) (list 0 0))
    ;; Neu doi tuong co mau ACI truc tiep (DXF 62 khac 256 va khac 0)
    ((and col62 (/= col62 256)) (list 62 (abs col62)))
    ;; Neu la ByLayer: tra cuu tu Layer Table (gom ca DXF 420 TrueColor cua Layer)
    (T
     (if (setq layEnt (tgirr:get-layer-data lay))
       (progn
         (setq layCol420 (cdr (assoc 420 layEnt)))
         (setq layCol    (cdr (assoc 62 layEnt)))
         (setq layCol    (abs (if layCol layCol 7)))
         (if layCol420
           (list 420 layCol420 layCol)
           (list 62 layCol)))
       (list 62 7)))))

;; Doi mau ACI (1-255) sang RGB bang AcCmColor (fallback 1-9 neu COM khong co)
(defun tgirr:get-cmcolor-obj (/ obj pid)
  (if (not *TGIRR:CMCOLOR-TRIED*)
    (progn
      (setq *TGIRR:CMCOLOR-TRIED* T)
      (foreach pid '("AutoCAD.AcCmColor.1" "ZWCAD.AcCmColor.1" "GStarCAD.AcCmColor.27" "GstarCAD.AcCmColor.1" "AcCmColor")
        (if (not *TGIRR:CMCOLOR-OBJ*)
          (progn
            (setq obj (vl-catch-all-apply 'vlax-create-object (list pid)))
            (if (and (not (vl-catch-all-error-p obj)) obj)
              (setq *TGIRR:CMCOLOR-OBJ* obj)))))))
  *TGIRR:CMCOLOR-OBJ*)

(defun tgirr:aci->rgb (aci / obj r g b)
  (setq obj (tgirr:get-cmcolor-obj))
  (if (and obj (numberp aci) (>= aci 1) (<= aci 255))
    (progn
      (vl-catch-all-apply 'vla-put-ColorIndex (list obj aci))
      (setq r (vl-catch-all-apply 'vla-get-Red   (list obj))
            g (vl-catch-all-apply 'vla-get-Green (list obj))
            b (vl-catch-all-apply 'vla-get-Blue  (list obj)))
      (if (or (vl-catch-all-error-p r) (vl-catch-all-error-p g) (vl-catch-all-error-p b))
        (setq obj nil))))
  (if (and (numberp r) (numberp g) (numberp b))
    (list r g b)
    (cond
      ((= aci 1) '(255 0 0))       ; Red
      ((= aci 2) '(255 255 0))     ; Yellow
      ((= aci 3) '(0 255 0))       ; Green
      ((= aci 4) '(0 255 255))     ; Cyan
      ((= aci 5) '(0 0 255))       ; Blue
      ((= aci 6) '(255 0 255))     ; Magenta
      ((or (= aci 7) (= aci 0) (= aci 256)) '(255 255 255)) ; White/Black
      ((= aci 8) '(128 128 128))   ; Dark Gray
      ((= aci 9) '(192 192 192))   ; Light Gray
      (T nil))))

;; So sanh 2 mau sac co tuong dong khong (ho tro TrueColor vs TrueColor, ACI vs ACI, TrueColor vs ACI, ByBlock)
(defun tgirr:colors-match-p (c1 c2 / t1 v1 t2 v2 aci1 aci2 rgb1 rgb2 r1 g1 b1 r2 g2 b2)
  (if (and c1 c2)
    (progn
      (setq t1 (car c1) v1 (cadr c1)
            t2 (car c2) v2 (cadr c2))
      (cond
        ;; TH0: Ca 2 la ByBlock
        ((and (= t1 0) (= t2 0)) T)

        ;; TH1: Ca 2 cung la TrueColor 420
        ((and (= t1 420) (= t2 420))
         (setq r1 (lsh (logand v1 16711680) -16)
               g1 (lsh (logand v1 65280) -8)
               b1 (logand v1 255)
               r2 (lsh (logand v2 16711680) -16)
               g2 (lsh (logand v2 65280) -8)
               b2 (logand v2 255))
         (and (<= (abs (- r1 r2)) 20)
              (<= (abs (- g1 g2)) 20)
              (<= (abs (- b1 b2)) 20)))

        ;; TH2: Ca 2 cung la ACI 62
        ((and (= t1 62) (= t2 62))
         (= v1 v2))

        ;; TH3: 1 ben TrueColor 420, 1 ben ACI 62
        ((and (= t1 420) (= t2 62))
         (setq aci1 (caddr c1))
         (if (and aci1 (= aci1 v2) (/= aci1 256))
           T
           (progn
             (setq rgb2 (tgirr:aci->rgb v2))
             (if rgb2
               (progn
                 (setq r1 (lsh (logand v1 16711680) -16)
                       g1 (lsh (logand v1 65280) -8)
                       b1 (logand v1 255)
                       r2 (car rgb2) g2 (cadr rgb2) b2 (caddr rgb2))
                 (and (<= (abs (- r1 r2)) 30)
                      (<= (abs (- g1 g2)) 30)
                      (<= (abs (- b1 b2)) 30)))
               nil))))

        ((and (= t1 62) (= t2 420))
         (setq aci2 (caddr c2))
         (if (and aci2 (= v1 aci2) (/= aci2 256))
           T
           (progn
             (setq rgb1 (tgirr:aci->rgb v1))
             (if rgb1
               (progn
                 (setq r2 (lsh (logand v2 16711680) -16)
                       g2 (lsh (logand v2 65280) -8)
                       b2 (logand v2 255)
                       r1 (car rgb1) g1 (cadr rgb1) b1 (caddr rgb1))
                 (and (<= (abs (- r1 r2)) 30)
                      (<= (abs (- g1 g2)) 30)
                      (<= (abs (- b1 b2)) 30)))
               nil))))

        (T nil)))
    nil))

;; Dinh dang chuoi mo ta mau sac
(defun tgirr:format-color-str (colInfo / typ val)
  (setq typ (car colInfo) val (cadr colInfo))
  (cond
    ((= typ 0) "ByBlock")
    ((= typ 420)
     (strcat "RGB (" (itoa (lsh (logand val 16711680) -16)) ","
                     (itoa (lsh (logand val 65280) -8)) ","
                     (itoa (logand val 255)) ")"))
    ((= typ 62)
     (strcat "Color " (itoa val)))
    (T "ByLayer")))

;; Ham lay kieu duong net thuc te (ByLayer tra cuu tu Layer Table)
(defun tgirr:get-effective-ltype (ent / ed lt lay layEnt)
  (setq ed (entget ent))
  (setq lt (cdr (assoc 6 ed)))
  (if (or (null lt) (= (strcase lt) "BYLAYER"))
    (progn
      (setq lay (cdr (assoc 8 ed)))
      (if (and lay (setq layEnt (tblsearch "LAYER" lay)))
        (setq lt (cdr (assoc 6 layEnt)))
        (setq lt "CONTINUOUS"))
      (if (or (null lt) (= lt "")) (setq lt "CONTINUOUS"))
      (strcase lt))
    (strcase lt)))

;; So sanh 2 ten Hatch Pattern (chuan hoa khong phan biet hoa thuong, bo dau * va _ o dau)
(defun tgirr:match-hatch-pattern (p1 p2 / s1 s2)
  (setq s1 (if (and p1 (= (type p1) 'STR) (/= p1 "")) (vl-string-trim " *_" (strcase p1)) "SOLID")
        s2 (if (and p2 (= (type p2) 'STR) (/= p2 "")) (vl-string-trim " *_" (strcase p2)) "SOLID"))
  (= s1 s2))

;; Ham lam sach noi dung MTEXT de so sanh (khong an chuoi sau \U+xxxx khi co dau ';')
(defun tgirr:clean-text (str / len i ch chNext out stackContent pos)
  (if (and str (= (type str) 'STR))
    (progn
      (setq len (strlen str) i 1 out "")
      (while (<= i len)
        (setq ch (substr str i 1))
        (cond
          ((= ch "\\")
           (setq i (1+ i))
           (if (<= i len)
             (progn
               (setq chNext (substr str i 1))
               (cond
                 ((= chNext "P")
                  (setq out (strcat out " ") i (1+ i)))
                 ((or (= chNext "\\") (= chNext "{") (= chNext "}"))
                  (setq out (strcat out chNext) i (1+ i)))
                 ((= chNext "~")
                  (setq out (strcat out " ") i (1+ i)))
                 ((vl-position (strcase chNext) '("L" "O" "K" "X"))
                  (setq i (1+ i)))
                 ((and (or (= chNext "U") (= chNext "u"))
                       (<= (+ i 5) len)
                       (= (substr str (1+ i) 1) "+"))
                  (setq out (strcat out (substr str (1- i) 7))
                        i (+ i 6)))
                 ((or (= chNext "S") (= chNext "s"))
                  (setq i (1+ i) stackContent "")
                  (while (and (<= i len) (/= (substr str i 1) ";"))
                    (setq stackContent (strcat stackContent (substr str i 1))
                          i (1+ i)))
                  (if (<= i len) (setq i (1+ i)))
                  (while (setq pos (vl-string-search "^" stackContent))
                    (setq stackContent (strcat (substr stackContent 1 pos) "/" (substr stackContent (+ pos 2)))))
                  (while (setq pos (vl-string-search "#" stackContent))
                    (setq stackContent (strcat (substr stackContent 1 pos) "/" (substr stackContent (+ pos 2)))))
                  (setq out (strcat out stackContent)))
                 ((vl-position (strcase chNext) '("F" "C" "H" "W" "Q" "A" "T" "P"))
                  (setq i (1+ i))
                  (while (and (<= i len) (/= (substr str i 1) ";"))
                    (setq i (1+ i)))
                  (if (<= i len) (setq i (1+ i))))
                 (T
                  (setq i (1+ i)))))))
          ((or (= ch "{") (= ch "}"))
           (setq i (1+ i)))
          ((or (= ch "\n") (= ch "\r"))
           (setq out (strcat out " ") i (1+ i)))
          (T
           (setq out (strcat out ch) i (1+ i)))))
      (vl-string-trim " \t\r\n" out))
    ""))

;; Ham lay noi dung chu cua TEXT hoac MTEXT (ho tro pure DXF fallback cho GstarCAD)
(defun tgirr:get-text (ent / ed typ txt str)
  (setq ed (entget ent))
  (setq typ (cdr (assoc 0 ed)))
  (if (= typ "TEXT")
    (if (cdr (assoc 1 ed)) (cdr (assoc 1 ed)) "")
    (progn
      ;; Thu qua ActiveX TextString truoc
      (setq txt (vl-catch-all-apply
                  '(lambda (/ obj)
                     (setq obj (vlax-ename->vla-object ent))
                     (if (vlax-property-available-p obj 'TextString)
                       (vla-get-textstring obj)
                       nil))))
      (if (or (vl-catch-all-error-p txt) (null txt) (= txt ""))
        ;; Fallback pure DXF ghep chuoi nhom 3 va 1
        (progn
          (setq str "")
          (foreach x ed
            (if (or (= (car x) 3) (= (car x) 1))
              (setq str (strcat str (cdr x)))))
          str)
        txt))))

;; Ham lay ten block (ho tro Dynamic Block EffectiveName ca ActiveX lan Block Table Record)
(defun tgirr:get-block-name (ent / ed bname name blkObj blkRec xdict dict origName)
  (setq ed (entget ent))
  (setq bname (cdr (assoc 2 ed)))
  ;; 1. Thu qua ActiveX EffectiveName
  (setq name
    (vl-catch-all-apply
      '(lambda (/ obj)
         (setq obj (vlax-ename->vla-object ent))
         (if (vlax-property-available-p obj 'EffectiveName)
           (vla-get-effectivename obj)
           nil))))
  (if (or (vl-catch-all-error-p name) (null name) (= name ""))
    (setq name bname))
  ;; 2. Neu van la anonymous block (*U...), thu tim ten goc qua Block Table Record
  (if (and name bname (wcmatch (strcase name) "`*U*"))
    (progn
      (setq blkObj (vl-catch-all-apply 'tblobjname (list "BLOCK" bname)))
      (if (and (not (vl-catch-all-error-p blkObj)) blkObj
               (setq blkRec (entget blkObj))
               (setq xdict (cdr (assoc 360 blkRec)))
               (setq dict (dictsearch xdict "ACAD_ENHANCEDBLOCK")))
        (if (setq origName (cdr (assoc 300 dict)))
          (setq name origName)))))
  (if name name bname))

;; Lay cac diem trung gian cua 1 cung bulge trong OCS (khong gom diem dau/cuoi)
(defun tgirr:bulge-arc-points (p1 p2 bulge / x1 y1 x2 y2 k4 cx cy cen rad a0 sweep nSeg k ang out)
  (setq out '())
  (if (and p1 p2 (numberp bulge) (> (abs bulge) 1e-6) (> (distance p1 p2) 1e-8))
    (progn
      (setq x1 (car p1) y1 (cadr p1)
            x2 (car p2) y2 (cadr p2)
            k4 (/ (- 1.0 (* bulge bulge)) (* 4.0 bulge))
            cx (+ (/ (+ x1 x2) 2.0) (* (- y1 y2) k4))
            cy (+ (/ (+ y1 y2) 2.0) (* (- x2 x1) k4))
            cen (list cx cy)
            rad (distance cen p1)
            a0 (angle cen p1)
            sweep (* 4.0 (atan bulge))
            nSeg (max 4 (min 24 (fix (1+ (/ (abs sweep) (/ pi 12.0))))))
            k 1)
      (while (< k nSeg)
        (setq ang (+ a0 (* sweep (/ (float k) (float nSeg)))))
        (setq out (cons (list (+ cx (* rad (cos ang))) (+ cy (* rad (sin ang)))) out))
        (setq k (1+ k)))
      (setq out (reverse out))))
  out)

;; Ham lay danh sach dinh 2D WCS cua vung boundary (LWPOLYLINE co bulge, POLYLINE, CIRCLE, ELLIPSE, SPLINE)
(defun tgirr:get-poly-points (ent / ed typ pts ocsVerts bulges elev curPt curBlg isClosed flags is3D
                                    en vEd pt blg i nextI pA pB pZ cen rad ang maj ratio a b rot ex ey rx ry p1 pLast)
  (setq ed (entget ent))
  (setq typ (cdr (assoc 0 ed)))
  (setq pts '())
  (cond
    ((= typ "LWPOLYLINE")
     (setq elev (if (numberp (cdr (assoc 38 ed))) (cdr (assoc 38 ed)) 0.0))
     (setq flags (if (numberp (cdr (assoc 70 ed))) (cdr (assoc 70 ed)) 0))
     (setq isClosed (= (logand flags 1) 1))
     (setq ocsVerts '() bulges '() curPt nil curBlg 0.0)
     (foreach x ed
       (cond
         ((= (car x) 10)
          (if curPt
            (setq ocsVerts (cons curPt ocsVerts)
                  bulges   (cons curBlg bulges)))
          (setq curPt (list (cadr x) (caddr x))
                curBlg 0.0))
         ((= (car x) 42)
          (setq curBlg (cdr x)))))
     (if curPt
       (setq ocsVerts (cons curPt ocsVerts)
             bulges   (cons curBlg bulges)))
     (setq ocsVerts (reverse ocsVerts)
           bulges   (reverse bulges))
     (setq i 0)
     (while (< i (length ocsVerts))
       (setq pA (nth i ocsVerts)
             blg (nth i bulges))
       (setq pts (cons (tgirr:ocs->wcs-2d (list (car pA) (cadr pA) elev) ent) pts))
       (if (or (< (1+ i) (length ocsVerts)) isClosed)
         (progn
           (setq nextI (rem (1+ i) (length ocsVerts)))
           (setq pB (nth nextI ocsVerts))
           (foreach ap (tgirr:bulge-arc-points pA pB blg)
             (setq pts (cons (tgirr:ocs->wcs-2d (list (car ap) (cadr ap) elev) ent) pts)))))
       (setq i (1+ i)))
     (setq pts (reverse pts)))

    ((= typ "POLYLINE")
     (setq flags (if (numberp (cdr (assoc 70 ed))) (cdr (assoc 70 ed)) 0))
     (setq isClosed (= (logand flags 1) 1))
     (setq is3D (/= (logand flags 8) 0))
     (setq en (entnext ent) ocsVerts '() bulges '())
     (while (and en (/= (cdr (assoc 0 (entget en))) "SEQEND"))
       (setq vEd (entget en))
       (if (= (cdr (assoc 0 vEd)) "VERTEX")
         (progn
           (setq pt (cdr (assoc 10 vEd))
                 blg (if (numberp (cdr (assoc 42 vEd))) (cdr (assoc 42 vEd)) 0.0))
           (if pt
             (setq ocsVerts (cons pt ocsVerts)
                   bulges   (cons blg bulges)))))
       (setq en (entnext en)))
     (setq ocsVerts (reverse ocsVerts)
           bulges   (reverse bulges))
     (setq i 0)
     (while (< i (length ocsVerts))
       (setq pA (nth i ocsVerts)
             blg (nth i bulges)
             pZ (if (numberp (caddr pA)) (caddr pA) 0.0))
       (setq pts (cons (if is3D (list (car pA) (cadr pA)) (tgirr:ocs->wcs-2d pA ent)) pts))
       (if (and (not is3D) (or (< (1+ i) (length ocsVerts)) isClosed))
         (progn
           (setq nextI (rem (1+ i) (length ocsVerts)))
           (setq pB (nth nextI ocsVerts))
           (foreach ap (tgirr:bulge-arc-points (list (car pA) (cadr pA)) (list (car pB) (cadr pB)) blg)
             (setq pts (cons (tgirr:ocs->wcs-2d (list (car ap) (cadr ap) pZ) ent) pts)))))
       (setq i (1+ i)))
     (setq pts (reverse pts)))

    ((= typ "CIRCLE")
     (setq cen (cdr (assoc 10 ed))
           rad (cdr (assoc 40 ed))
           ang 0.0)
     (if (and cen rad)
       (progn
         (setq pZ (if (numberp (caddr cen)) (caddr cen) 0.0))
         (repeat 36
           (setq pts (cons (tgirr:ocs->wcs-2d
                             (list (+ (car cen) (* rad (cos ang)))
                                   (+ (cadr cen) (* rad (sin ang)))
                                   pZ)
                             ent)
                           pts)
                 ang (+ ang (/ (* 2.0 pi) 36.0))))
         (setq pts (reverse pts)))))

    ((= typ "ELLIPSE")
     (setq cen   (cdr (assoc 10 ed))
           maj   (cdr (assoc 11 ed))
           ratio (cdr (assoc 40 ed))
           ang   0.0)
     (if (and cen maj ratio)
       (progn
         (setq a   (sqrt (+ (* (car maj) (car maj)) (* (cadr maj) (cadr maj))))
               b   (* a ratio)
               rot (atan (cadr maj) (car maj)))
         (repeat 36
           (setq ex (* a (cos ang))
                 ey (* b (sin ang))
                 rx (+ (* ex (cos rot)) (- (* ey (sin rot))))
                 ry (+ (* ex (sin rot)) (* ey (cos rot))))
           (setq pts (cons (list (+ (car cen) rx) (+ (cadr cen) ry)) pts)
                 ang (+ ang (/ (* 2.0 pi) 36.0))))
         (setq pts (reverse pts)))))

    ((= typ "SPLINE")
     (foreach x ed
       (if (and (vl-position (car x) '(10 11)) (listp (cdr x)) (numberp (cadr x)) (numberp (caddr x)))
         (setq pts (cons (list (cadr x) (caddr x)) pts))))
     (setq pts (reverse pts)))

    (T nil))

  ;; Loai bo dinh cuoi bi trung voi dinh dau
  (if (and pts (> (length pts) 2))
    (progn
      (setq p1 (car pts) pLast (last pts))
      (if (< (distance p1 pLast) 1e-4)
        (setq pts (reverse (cdr (reverse pts)))))))
  pts)

;; Tinh bounding box hinh chu nhat cua tap diem (minX minY maxX maxY)
(defun tgirr:pts-bounding-box (pts / minX minY maxX maxY p x y)
  (if pts
    (progn
      (setq p (car pts) minX (car p) maxX (car p) minY (cadr p) maxY (cadr p))
      (foreach pt (cdr pts)
        (setq x (car pt) y (cadr pt))
        (if (< x minX) (setq minX x))
        (if (> x maxX) (setq maxX x))
        (if (< y minY) (setq minY y))
        (if (> y maxY) (setq maxY y)))
      (list minX minY maxX maxY))
    nil))

;; Kiem tra mot diem co nam trong polygon hay khong (ray casting; khong dat ten bien trung 'pi')
(defun tgirr:point-in-poly (pt poly / x y inside j i ptI ptJ xi yi xj yj)
  (setq x (car pt) y (cadr pt) inside nil
        j (1- (length poly)) i 0)
  (while (< i (length poly))
    (setq ptI (nth i poly) ptJ (nth j poly)
          xi (car ptI) yi (cadr ptI)
          xj (car ptJ) yj (cadr ptJ))
    (if (and (/= (> yi y) (> yj y))
             (< x (+ xi (/ (* (- xj xi) (- y yi)) (- yj yi)))))
      (setq inside (not inside)))
    (setq j i i (1+ i)))
  inside)

;; Kiem tra nhanh bounding box truoc khi goi ray casting
(defun tgirr:point-in-poly-fast (pt poly pBox / px py)
  (if (and pt poly)
    (progn
      (setq px (car pt) py (cadr pt))
      (if pBox
        (if (and (>= px (car pBox))
                 (<= px (caddr pBox))
                 (>= py (cadr pBox))
                 (<= py (cadddr pBox)))
          (tgirr:point-in-poly pt poly)
          nil)
        (tgirr:point-in-poly pt poly)))
    nil))

;; Kiem tra tam bounding box ActiveX co nam trong polygon hay khong
(defun tgirr:bbox-center-in-poly-p (ent poly pBox / pmin pmax mn mx cx cy)
  (setq pmin nil pmax nil)
  (vl-catch-all-apply
    '(lambda (/ obj)
       (setq obj (vlax-ename->vla-object ent))
       (vla-getboundingbox obj 'pmin 'pmax)))
  (if (and pmin pmax)
    (progn
      (setq mn (vlax-safearray->list pmin)
            mx (vlax-safearray->list pmax)
            cx (/ (+ (car mn) (car mx)) 2.0)
            cy (/ (+ (cadr mn) (cadr mx)) 2.0))
      (tgirr:point-in-poly-fast (list cx cy) poly pBox))
    nil))

;; Kiem tra doi tuong co nam trong polygon poly hay khong (chuan hoa WCS, an toan tren GstarCAD)
(defun tgirr:entity-in-poly-p (ent poly pBox / ed typ ins p1 p2 cen rad a1 a2 pZ ptsList pt in en x hAln vAln flags is3D after91)
  (setq ed (entget ent))
  (setq typ (cdr (assoc 0 ed)))
  (cond
    ;; 1. BLOCK (INSERT) - kiem tra diem chen (OCS -> WCS)
    ((= typ "INSERT")
     (setq ins (tgirr:ocs->wcs-2d (cdr (assoc 10 ed)) ent))
     (and ins (tgirr:point-in-poly-fast ins poly pBox)))

    ;; 2. TEXT - kiem tra diem chen / can le (xu ly ca khi thieu 72/73 va Aligned/Fit)
    ((= typ "TEXT")
     (setq hAln (if (numberp (cdr (assoc 72 ed))) (cdr (assoc 72 ed)) 0)
           vAln (if (numberp (cdr (assoc 73 ed))) (cdr (assoc 73 ed)) 0)
           p1 (tgirr:ocs->wcs-2d (cdr (assoc 10 ed)) ent)
           p2 (tgirr:ocs->wcs-2d (cdr (assoc 11 ed)) ent))
     (cond
       ((and (= hAln 0) (= vAln 0))
        (and p1 (tgirr:point-in-poly-fast p1 poly pBox)))
       ((or (= hAln 3) (= hAln 5))
        (or (and p1 (tgirr:point-in-poly-fast p1 poly pBox))
            (and p2 (tgirr:point-in-poly-fast p2 poly pBox))))
       (T
        (setq ins (if p2 p2 p1))
        (and ins (tgirr:point-in-poly-fast ins poly pBox)))))

    ;; 3. MTEXT - kiem tra diem chen (WCS)
    ((= typ "MTEXT")
     (setq ins (cdr (assoc 10 ed)))
     (and ins (tgirr:point-in-poly-fast (list (car ins) (cadr ins)) poly pBox)))

    ;; 4. POINT - kiem tra diem (WCS)
    ((= typ "POINT")
     (setq ins (cdr (assoc 10 ed)))
     (and ins (tgirr:point-in-poly-fast (list (car ins) (cadr ins)) poly pBox)))

    ;; 5. CIRCLE - kiem tra tam (OCS -> WCS)
    ((= typ "CIRCLE")
     (setq cen (tgirr:ocs->wcs-2d (cdr (assoc 10 ed)) ent))
     (and cen (tgirr:point-in-poly-fast cen poly pBox)))

    ;; 6. ARC - kiem tra tam hoac diem bat dau / ket thuc (OCS -> WCS)
    ((= typ "ARC")
     (setq cen (cdr (assoc 10 ed))
           rad (cdr (assoc 40 ed))
           a1  (cdr (assoc 50 ed))
           a2  (cdr (assoc 51 ed)))
     (if (and cen rad (numberp a1) (numberp a2))
       (progn
         (setq pZ (if (numberp (caddr cen)) (caddr cen) 0.0))
         (or (tgirr:point-in-poly-fast (tgirr:ocs->wcs-2d cen ent) poly pBox)
             (tgirr:point-in-poly-fast
               (tgirr:ocs->wcs-2d
                 (append (polar (list (car cen) (cadr cen)) a1 rad) (list pZ))
                 ent)
               poly pBox)
             (tgirr:point-in-poly-fast
               (tgirr:ocs->wcs-2d
                 (append (polar (list (car cen) (cadr cen)) a2 rad) (list pZ))
                 ent)
               poly pBox)))
       nil))

    ;; 7. LINE - kiem tra diem dau, diem cuoi hoac trung diem (WCS)
    ((= typ "LINE")
     (setq p1 (cdr (assoc 10 ed))
           p2 (cdr (assoc 11 ed)))
     (if (and p1 p2)
       (or (tgirr:point-in-poly-fast (list (car p1) (cadr p1)) poly pBox)
           (tgirr:point-in-poly-fast (list (car p2) (cadr p2)) poly pBox)
           (tgirr:point-in-poly-fast (list (/ (+ (car p1) (car p2)) 2.0)
                                           (/ (+ (cadr p1) (cadr p2)) 2.0)) poly pBox))
       nil))

    ;; 8. LWPOLYLINE - bat ky dinh nao nam trong bound (OCS -> WCS)
    ((= typ "LWPOLYLINE")
     (setq pZ (if (numberp (cdr (assoc 38 ed))) (cdr (assoc 38 ed)) 0.0))
     (setq ptsList '() in nil)
     (foreach x ed
       (if (= (car x) 10)
         (setq ptsList (cons (tgirr:ocs->wcs-2d (list (cadr x) (caddr x) pZ) ent) ptsList))))
     (foreach pt ptsList
       (if (and (not in) pt (tgirr:point-in-poly-fast pt poly pBox))
         (setq in T)))
     in)

    ;; 9. POLYLINE (2D/3D heavy)
    ((= typ "POLYLINE")
     (setq flags (if (numberp (cdr (assoc 70 ed))) (cdr (assoc 70 ed)) 0))
     (setq is3D (/= (logand flags 8) 0))
     (setq en (entnext ent) in nil)
     (while (and en (/= (cdr (assoc 0 (entget en))) "SEQEND"))
       (if (= (cdr (assoc 0 (entget en))) "VERTEX")
         (progn
           (setq pt (cdr (assoc 10 (entget en))))
           (if pt
             (setq pt (if is3D (list (car pt) (cadr pt)) (tgirr:ocs->wcs-2d pt ent))))
           (if (and (not in) pt (tgirr:point-in-poly-fast pt poly pBox))
             (setq in T))))
       (setq en (entnext en)))
     in)

    ;; 10. HATCH - bo qua diem cao do DXF 10 dau tien (truoc nhom 91), tranh chon nham hatch ngoai bound
    ((= typ "HATCH")
     (setq in nil after91 nil)
     (foreach x ed
       (if (= (car x) 91) (setq after91 T))
       (if (and after91 (not in) (= (car x) 10) (listp (cdr x)) (numberp (cadr x)) (numberp (caddr x)))
         (if (tgirr:point-in-poly-fast (list (cadr x) (caddr x)) poly pBox)
           (setq in T))))
     (if (not in)
       (setq in (tgirr:bbox-center-in-poly-p ent poly pBox)))
     in)

    ;; 11. MAC DINH (DIMENSION, LEADER, SOLID, MULTILEADER, SPLINE, ...)
    (T
     (setq in nil)
     (foreach x ed
       (if (and (not in) (vl-position (car x) '(10 11 12 13 14))
                (listp (cdr x)) (numberp (cadr x)) (numberp (caddr x)))
         (if (tgirr:point-in-poly-fast (list (cadr x) (caddr x)) poly pBox)
           (setq in T))))
     (if (not in)
       (setq in (tgirr:bbox-center-in-poly-p ent poly pBox)))
     in)))

;; Ham dung chung: chon boundary (tra ve (entBound pts pBox) hoac (nil nil nil))
(defun tgirr:pick-bound (promptAsk promptInvalid / entBound pts pBox)
  (prompt promptAsk)
  (setq entBound (car (entsel)))
  (setq pts nil pBox nil)
  (if entBound
    (progn
      (setq pts (tgirr:get-poly-points entBound))
      (if (and pts (> (length pts) 2))
        (setq pBox (tgirr:pts-bounding-box pts))
        (progn
          (prompt promptInvalid)
          (setq pts nil pBox nil entBound nil)))))
  (list entBound pts pBox))

;; Ham dung chung: xac dinh khong gian (410) cua doi tuong mau (xu ly dung khi dung trong Viewport Layout)
(defun tgirr:entity-space (ed / sp)
  (setq sp (cdr (assoc 410 ed)))
  (if (and sp (= (type sp) 'STR) (/= sp ""))
    sp
    (if (= (getvar "TILEMODE") 1) "Model" (getvar "CTAB"))))

;; Ham dung chung: thu thap ung vien theo Type, Layer (da escape wildcard) va Space (410)
(defun tgirr:collect-candidates (pts filterType mauLayer mauSpace promptSel / layPat ssCandidates)
  (setq layPat (tgirr:escape-wcmatch mauLayer))
  (if pts
    (progn
      (setq ssCandidates
        (ssget "_X" (list (cons 410 mauSpace)
                          (cons 0 filterType)
                          (cons 8 layPat))))
      (if (not ssCandidates)
        (setq ssCandidates (ssget "_X" (list (cons 0 filterType) (cons 8 layPat))))))
    (progn
      (prompt promptSel)
      (setq ssCandidates (ssget (list (cons 0 filterType) (cons 8 layPat))))
      (if (not ssCandidates)
        (setq ssCandidates
          (ssget "_X" (list (cons 410 mauSpace)
                            (cons 0 filterType)
                            (cons 8 layPat)))))
      (if (not ssCandidates)
        (setq ssCandidates (ssget "_X" (list (cons 0 filterType) (cons 8 layPat)))))))
  ssCandidates)

;; Ham dung chung: ap dung tap chon grip va canh bao neu PICKFIRST dang tat
(defun tgirr:apply-pickset (ssNew / cnt)
  (setq cnt (if ssNew (sslength ssNew) 0))
  (if (> cnt 0)
    (progn
      (sssetfirst nil ssNew)
      (if (= (getvar "PICKFIRST") 0)
        (prompt "\n[Luu y] Bien PICKFIRST dang bang 0 nen khong hien doi tuong chon truoc; hay dat PICKFIRST = 1."))))
  cnt)

;;; -------------------------------------------------------------
;;; LENH SBS: SELECT BY SAMPLE
;;; Chon doi tuong cung loai/mau trong Polyline bound (hoac toan ban ve)
;;; -------------------------------------------------------------
(defun c:SBS (/ boundInfo entBound pts pBox entMau edMau mauType mauLayer mauSpace
                mauColorInfo mauLtype mauBlockName mauHatchPat ssCandidates ssNew
                i e ed eType eBlk matchOk)
  (vl-load-com)
  (tgirr:ensure-strings)

  ;; 1. Chon boundary (hoac Enter de chon khong can bound)
  (setq boundInfo (tgirr:pick-bound
                    (TGIRR:STR "SBS_N_SBS_CHON_VUNG_BOUND_POLYLI")
                    (TGIRR:STR "SBS_N_SBS_DOI_TUONG_CHON_KHONG_T"))
        entBound  (car boundInfo)
        pts       (cadr boundInfo)
        pBox      (caddr boundInfo))

  ;; 2. Chon doi tuong mau
  (prompt (TGIRR:STR "SBS_N_SBS_CHON_1_DOI_TUONG_MAU_D"))
  (setq entMau (car (entsel)))
  (if (not entMau)
    (prompt (TGIRR:STR "SBS_N_SBS_CHUA_CHON_DOI_TUONG_MA"))
    (progn
      ;; Lay thuoc tinh doi tuong mau
      (setq edMau        (entget entMau))
      (setq mauType      (cdr (assoc 0 edMau)))
      (setq mauLayer     (cdr (assoc 8 edMau)))
      (setq mauSpace     (tgirr:entity-space edMau))
      (setq mauColorInfo (tgirr:get-color entMau))
      (setq mauLtype     (tgirr:get-effective-ltype entMau))
      (setq mauBlockName (if (= mauType "INSERT") (tgirr:get-block-name entMau) nil))
      (setq mauHatchPat  (if (= mauType "HATCH") (cdr (assoc 2 edMau)) nil))

      ;; 3. Thu thap doi tuong ung vien
      (setq ssCandidates
        (tgirr:collect-candidates pts mauType mauLayer mauSpace
                                  (TGIRR:STR "SBS_N_SBS_QUET_CHON_VUNG_LOC_THE")))

      (if ssCandidates
        (progn
          (setq ssNew (ssadd))
          (setq i 0)
          (while (< i (sslength ssCandidates))
            (setq e (ssname ssCandidates i))
            (if (/= e entBound)
              (progn
                (setq ed (entget e))
                (setq eType (cdr (assoc 0 ed)))

                ;; Kiem tra cac tieu chi
                (setq matchOk
                  (and
                    (= eType mauType)
                    (= (strcase (tgirr:entity-space ed)) (strcase mauSpace))
                    (= (strcase (cdr (assoc 8 ed))) (strcase mauLayer))
                    (tgirr:colors-match-p (tgirr:get-color e) mauColorInfo)
                    (= (tgirr:get-effective-ltype e) mauLtype)
                    (if (= mauType "INSERT")
                      (progn
                        (setq eBlk (tgirr:get-block-name e))
                        (and eBlk mauBlockName (= (strcase eBlk) (strcase mauBlockName))))
                      T)
                    (if (= mauType "HATCH")
                      (tgirr:match-hatch-pattern (cdr (assoc 2 ed)) mauHatchPat)
                      T)
                    (if pts
                      (tgirr:entity-in-poly-p e pts pBox)
                      T)))

                (if matchOk (ssadd e ssNew))))
            (setq i (1+ i)))

          (if (> (tgirr:apply-pickset ssNew) 0)
            (prompt
              (strcat
                (TGIRR:STR "SBS_N_SBS_DA_CHON")
                (itoa (sslength ssNew))
                (TGIRR:STR "SBS_DOI_TUONG_CUNG_THUOC_TINH")
                (if pts (TGIRR:STR "SBS_NAM_TRONG_BOUND") (TGIRR:STR "SBS_TREN_BAN_VE"))))
            (prompt (TGIRR:STR "SBS_N_SBS_KHONG_TIM_THAY_DOI_TUO"))))
        (prompt (TGIRR:STR "SBS_N_SBS_KHONG_TIM_THAY_DOI_TUO_2")))))
  (princ)
)

;;; -------------------------------------------------------------
;;; TGIRR CAD LISP - LENH SBSE / SBE / SE (SELECT BY SAMPLE EXACT)
;;; Loc doi tuong giong mau chinh xac (TEXT/MTEXT trung chu, INSERT trung EffectiveName...)
;;; Co the loc trong Polyline bound hoac Enter de loc khong can bound
;;; -------------------------------------------------------------
(defun c:SBSE (/ boundInfo entBound pts pBox entMau edMau mauType mauLayer mauSpace
                 mauColorInfo mauLtype mauText mauCleanText mauBlock mauHatchPat
                 mauHatchScale mauHatchAngle mauRadius mauDimStyle filterType
                 ssCandidates ssNew i e ed eType eBlk eDim matchExact eTxt)
  (vl-load-com)
  (tgirr:ensure-strings)

  ;; 1. Chon boundary (hoac Enter de chon khong can bound)
  (setq boundInfo (tgirr:pick-bound
                    (TGIRR:STR "SBS_N_SBSE_CHON_VUNG_BOUND_POLYL")
                    (TGIRR:STR "SBS_N_SBSE_DOI_TUONG_CHON_KHONG_"))
        entBound  (car boundInfo)
        pts       (cadr boundInfo)
        pBox      (caddr boundInfo))

  ;; 2. Chon doi tuong mau
  (prompt (TGIRR:STR "SBS_N_SBSE_CHON_1_DOI_TUONG_MAU_"))
  (setq entMau (car (entsel)))
  (if (not entMau)
    (prompt (TGIRR:STR "SBS_N_SBSE_CHUA_CHON_DOI_TUONG_M"))
    (progn
      ;; 3. Lay thuoc tinh doi tuong mau
      (setq edMau        (entget entMau))
      (setq mauType      (cdr (assoc 0 edMau)))
      (setq mauLayer     (cdr (assoc 8 edMau)))
      (setq mauSpace     (tgirr:entity-space edMau))
      (setq mauColorInfo (tgirr:get-color entMau))
      (setq mauLtype     (tgirr:get-effective-ltype entMau))

      ;; Neu mau la TEXT / MTEXT -> trich xuat noi dung chu
      (if (vl-position mauType '("TEXT" "MTEXT"))
        (progn
          (setq mauText (tgirr:get-text entMau))
          (setq mauCleanText (tgirr:clean-text mauText))))

      ;; Neu mau la INSERT (Block) -> lay ten chuan (Dynamic Block)
      (if (= mauType "INSERT")
        (setq mauBlock (tgirr:get-block-name entMau)))

      ;; Neu mau la HATCH -> lay pattern, scale, goc xoay
      (if (= mauType "HATCH")
        (setq mauHatchPat   (cdr (assoc 2 edMau))
              mauHatchScale (cdr (assoc 41 edMau))
              mauHatchAngle (cdr (assoc 52 edMau))))

      ;; Neu mau la CIRCLE / ARC -> lay ban kinh
      (if (vl-position mauType '("CIRCLE" "ARC"))
        (setq mauRadius (cdr (assoc 40 edMau))))

      ;; Neu mau la DIMENSION -> lay DimStyle
      (if (= mauType "DIMENSION")
        (setq mauDimStyle (cdr (assoc 3 edMau))))

      ;; Loai loc: neu la TEXT/MTEXT thi loc chung "*TEXT"
      (setq filterType (if (vl-position mauType '("TEXT" "MTEXT")) "*TEXT" mauType))

      ;; 4. Thu thap doi tuong ung vien
      (setq ssCandidates
        (tgirr:collect-candidates pts filterType mauLayer mauSpace
                                  (TGIRR:STR "SBS_N_SBSE_QUET_CHON_VUNG_LOC_TH")))

      (if ssCandidates
        (progn
          (setq ssNew (ssadd))
          (setq i 0)
          (while (< i (sslength ssCandidates))
            (setq e (ssname ssCandidates i))
            (if (/= e entBound)
              (progn
                (setq ed (entget e))
                (setq eType (cdr (assoc 0 ed)))

                (if
                  (and
                    (= (strcase (tgirr:entity-space ed)) (strcase mauSpace))
                    (= (strcase (cdr (assoc 8 ed))) (strcase mauLayer))
                    (tgirr:colors-match-p (tgirr:get-color e) mauColorInfo)
                    (= (tgirr:get-effective-ltype e) mauLtype)
                    (if pts (tgirr:entity-in-poly-p e pts pBox) T))
                  (progn
                    (setq matchExact nil)

                    (cond
                      ;; TH1: TEXT hoac MTEXT -> trung noi dung chu
                      ((vl-position mauType '("TEXT" "MTEXT"))
                       (if (vl-position eType '("TEXT" "MTEXT"))
                         (progn
                           (setq eTxt (tgirr:get-text e))
                           (if (or (= mauText eTxt)
                                   (= mauCleanText (tgirr:clean-text eTxt))
                                   (= (strcase (tgirr:clean-text mauText)) (strcase (tgirr:clean-text eTxt))))
                             (setq matchExact T)))))

                      ;; TH2: Mau la Block (INSERT) -> trung ten block (ho tro Dynamic Block)
                      ((= mauType "INSERT")
                       (if (= eType "INSERT")
                         (progn
                           (setq eBlk (tgirr:get-block-name e))
                           (if (and eBlk mauBlock (= (strcase mauBlock) (strcase eBlk)))
                             (setq matchExact T)))))

                      ;; TH3: Mau la HATCH -> trung pattern, scale va goc xoay
                      ((= mauType "HATCH")
                       (if (= eType "HATCH")
                         (if (and (tgirr:match-hatch-pattern (cdr (assoc 2 ed)) mauHatchPat)
                                  (or (null mauHatchScale) (null (cdr (assoc 41 ed)))
                                      (equal (cdr (assoc 41 ed)) mauHatchScale 1e-4))
                                  (or (null mauHatchAngle) (null (cdr (assoc 52 ed)))
                                      (equal (cdr (assoc 52 ed)) mauHatchAngle 1e-4)))
                           (setq matchExact T))))

                      ;; TH4: Mau la CIRCLE hoac ARC -> trung ban kinh
                      ((vl-position mauType '("CIRCLE" "ARC"))
                       (if (= eType mauType)
                         (if (and mauRadius (numberp (cdr (assoc 40 ed)))
                                  (equal (cdr (assoc 40 ed)) mauRadius 1e-4))
                           (setq matchExact T))))

                      ;; TH5: Mau la DIMENSION -> trung DimStyle (chong loi khi thieu DXF 3)
                      ((= mauType "DIMENSION")
                       (if (= eType "DIMENSION")
                         (progn
                           (setq eDim (cdr (assoc 3 ed)))
                           (if (or (and (null mauDimStyle) (null eDim))
                                   (and mauDimStyle eDim (= (strcase eDim) (strcase mauDimStyle))))
                             (setq matchExact T)))))

                      ;; Mac dinh (LINE, LWPOLYLINE, SPLINE...): cung loai doi tuong
                      (T
                       (if (= eType mauType)
                         (setq matchExact T))))

                    (if matchExact (ssadd e ssNew))))))
            (setq i (1+ i)))

          (if (> (tgirr:apply-pickset ssNew) 0)
            (prompt
              (strcat
                (TGIRR:STR "SBS_N_SBSE_DA_CHON")
                (itoa (sslength ssNew))
                (TGIRR:STR "SBS_DOI_TUONG_TRUNG_KHOP_CHINH_X")
                (if pts (TGIRR:STR "SBS_NAM_TRONG_BOUND") (TGIRR:STR "SBS_TREN_BAN_VE"))))
            (prompt (TGIRR:STR "SBS_N_SBSE_KHONG_TIM_THAY_DOI_TU"))))
        (prompt (TGIRR:STR "SBS_N_SBSE_KHONG_TIM_THAY_DOI_TU_2")))))
  (princ)
)

;; Dinh nghia cac lenh tat cho SBSE: SBE va SE
(defun c:SBE () (c:SBSE))
(defun c:SE  () (c:SBSE))

;;; -------------------------------------------------------------
;;; TGIRR CAD LISP - LENH SCH / SH (SELECT COLOR HATCH)
;;; Chon nhanh tat ca cac Hatch co cung Mau sac va Pattern theo mau
;;; Hoan toan khong can duong Bound bao quanh!
;;; -------------------------------------------------------------
(defun c:SCH (/ entMau edMau patMau layMau colInfo ssCandidates ssSel idx cand edC layC patC colC
                sameLay samePat sameCol isGenericLay)
  (vl-load-com)
  (tgirr:ensure-strings)
  (prompt (TGIRR:STR "SBS_N_SCH_CHON_1_DOI_TUONG_HATCH"))
  (setq entMau (car (entsel)))
  (if (and entMau (= (cdr (assoc 0 (entget entMau))) "HATCH"))
    (progn
      (setq edMau   (entget entMau)
            patMau  (cdr (assoc 2 edMau))
            layMau  (cdr (assoc 8 edMau))
            colInfo (tgirr:get-color entMau))
      (prompt
        (strcat (TGIRR:STR "SBS_N_SCH_MAU_LAYER") layMau
                "\", Pattern = \"" (if (and patMau (/= patMau "")) patMau "SOLID")
                "\", Mau = " (tgirr:format-color-str colInfo)))
      (prompt (TGIRR:STR "SBS_N_SCH_QUET_CHON_VUNG_LOC_HAT"))
      (setq ssCandidates (ssget '((0 . "HATCH"))))
      (if (not ssCandidates)
        (progn
          (prompt (TGIRR:STR "SBS_N_SCH_DANG_TIM_TAT_CA_HATCH_"))
          (setq ssCandidates
            (ssget "_X"
              (list
                '(0 . "HATCH")
                (cons 410 (tgirr:entity-space edMau)))))
          (if (not ssCandidates)
            (setq ssCandidates (ssget "_X" '((0 . "HATCH")))))))
      (if ssCandidates
        (progn
          (setq ssSel (ssadd))
          (setq idx 0)
          (while (< idx (sslength ssCandidates))
            (setq cand (ssname ssCandidates idx)
                  edC  (entget cand)
                  layC (cdr (assoc 8 edC))
                  patC (cdr (assoc 2 edC))
                  colC (tgirr:get-color cand))

            ;; Tieu chi so khop thong minh va linh hoat:
            ;; 1. Cung Layer chuyen dung (khong phai layer chung 0/DEFPOINTS)
            ;; 2. Cung Mau sac thuc te va cung kieu Pattern
            ;; 3. Cung Layer va cung Pattern (ke ca tren layer chung)
            (setq sameLay (= (strcase layC) (strcase layMau))
                  samePat (tgirr:match-hatch-pattern patC patMau)
                  sameCol (tgirr:colors-match-p colC colInfo)
                  isGenericLay (or (= (strcase layMau) "0")
                                   (= (strcase layMau) "DEFPOINTS")
                                   (= (strcase layMau) "HATCH")))

            (if (or
                  (and sameLay (not isGenericLay))
                  (and sameCol samePat)
                  (and sameLay samePat))
              (ssadd cand ssSel))
            (setq idx (1+ idx)))
          (if (> (tgirr:apply-pickset ssSel) 0)
            (prompt
              (strcat (TGIRR:STR "SBS_N_SCH_DA_CHON") (itoa (sslength ssSel)) (TGIRR:STR "SBS_HATCH_PHU_HOP_THEO_MAU_LAYER") layMau "\", " (TGIRR:STR "SBS_MAU") (tgirr:format-color-str colInfo) ")."))
            (prompt (TGIRR:STR "SBS_N_SCH_KHONG_TIM_THAY_HATCH_N"))))
        (prompt (TGIRR:STR "SBS_N_SCH_KHONG_TIM_THAY_DOI_TUO"))))
    (prompt (TGIRR:STR "SBS_N_SCH_DOI_TUONG_DUOC_CHON_KH")))
  (princ)
)

(defun c:SH () (c:SCH))

(prompt (TGIRR:STR "SBS_NTGIRR_DA_NAP_LENH_SBS_SBSE_"))
(princ)
