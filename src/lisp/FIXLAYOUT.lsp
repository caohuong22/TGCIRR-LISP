;;; ==========================================================================
;;; TGIRR CAD LISP - LAM SACH & KHOI PHUC LAYOUT (FIXLAYOUT)
;;;
;;; Tao lai tung Layout sach tu Layout cu (copy doi tuong qua ActiveX, giu
;;; trang thai bat/tat Viewport, thiet lap may in DWG To PDF.pc3, kho A3 mm,
;;; net monochrome.ctb, tu xoay 0/90 do, giu vung in/ty le va TabOrder).
;;; Tuong thich: AutoCAD, ZWCAD, GstarCAD (100% 7-bit ASCII).
;;; ==========================================================================
(vl-load-com)

(defun c:FIXLAYOUT (/ *error* _sa->list _list->sa2d _has-item _restore-env
                      acadObj doc layouts layers origEcho origRegen origTab lockedLayers
                      undoStarted plotter paper ctb mode layPairs pair tabOrd layName oldLay newLay tmpName idx
                      oldPlotType oldRot oldCenter oldOrigin oldUseStd oldStdScale oldUnits
                      oldPlotLW oldScaleLW oldShowPS oldW oldH pt1 pt2 p1 p2 hasWin dx dy num den
                      oldBlk newBlk ent d90 objList vpFlags sa copiedVar
                      newW newH targetRot curPlotType fallbackExtents paperLand oldEffLand
                      warnPlotter warnPaper warnCtb doneCount)

  ;; --- Cau hinh in mac dinh ---
  (setq plotter "DWG To PDF.pc3")
  (setq paper   "ISO_full_bleed_A3_(420.00_x_297.00_MM)")
  (setq ctb     "monochrome.ctb")

  ;; --- Cac ham ho tro noi bo ---
  (defun _sa->list (val)
    (cond
      ((= (type val) 'VARIANT)   (vlax-safearray->list (vlax-variant-value val)))
      ((= (type val) 'SAFEARRAY) (vlax-safearray->list val))
      ((listp val)               val)
    )
  )

  (defun _list->sa2d (pt / arr)
    (setq arr (vlax-make-safearray vlax-vbDouble '(0 . 1)))
    (vlax-safearray-fill arr (list (float (car pt)) (float (cadr pt))))
    arr
  )

  (defun _has-item (name varArr / lst)
    (if (and varArr (not (vl-catch-all-error-p varArr)))
      (progn
        (setq lst (_sa->list varArr))
        (vl-some '(lambda (x) (= (strcase x) (strcase name))) lst)
      )
    )
  )

  (defun _restore-env ()
    (foreach lyr lockedLayers
      (vl-catch-all-apply 'vla-put-Lock (list lyr :vlax-true))
    )
    (if (and origTab
             (not (vl-catch-all-error-p (vl-catch-all-apply 'vla-Item (list layouts origTab)))))
      (setvar "CTAB" origTab)
    )
    (if origRegen (setvar "REGENMODE" origRegen))
    (if origEcho  (setvar "CMDECHO" origEcho))
    (if (and doc undoStarted) (vla-EndUndoMark doc))
  )

  (defun *error* (msg)
    (if (not (wcmatch (strcase msg) "*BREAK,*CANCEL*,*EXIT*"))
      (princ (strcat "\nLoi trong FIXLAYOUT: " msg))
    )
    (_restore-env)
    (princ)
  )

  ;; --- Khoi tao ---
  (setq acadObj     (vlax-get-acad-object)
        doc         (vla-get-ActiveDocument acadObj)
        layouts     (vla-get-Layouts doc)
        layers      (vla-get-Layers doc)
        origEcho    (getvar "CMDECHO")
        origRegen   (getvar "REGENMODE")
        origTab     (getvar "CTAB")
        undoStarted nil
        doneCount   0
  )

  ;; Chon pham vi xu ly: Enter chay tat ca, C de test 1 layout hien hanh
  (initget "All Current")
  (setq mode (getkword "\nChon pham vi sua [All/Current] <All>: "))
  (if (not mode) (setq mode "All"))

  (if (and (= mode "Current") (= (strcase origTab) "MODEL"))
    (progn
      (princ "\nDang o tab Model. Hay chuyen sang Layout can sua hoac chon All.")
      (exit)
    )
  )

  ;; Thu thap danh sach Layout kem TabOrder
  (if (= mode "Current")
    (setq layPairs (list (cons (vla-get-TabOrder (vla-Item layouts origTab)) origTab)))
    (progn
      (vlax-for lay layouts
        (if (/= (strcase (vla-get-Name lay)) "MODEL")
          (setq layPairs (cons (cons (vla-get-TabOrder lay) (vla-get-Name lay)) layPairs))
        )
      )
      (setq layPairs (vl-sort layPairs '(lambda (a b) (< (car a) (car b)))))
    )
  )

  (if (not layPairs)
    (progn
      (princ "\nKhong tim thay Layout nao de xu ly.")
      (exit)
    )
  )

  ;; Canh bao neu ban ve dung STB (khong ap duoc CTB)
  (if (= (getvar "PSTYLEMODE") 0)
    (princ "\n[Canh bao] Ban ve dang dung he STB (khong ap duoc file .ctb). Hay chay CONVERTPSTYLES neu can.")
  )

  (vla-StartUndoMark doc)
  (setq undoStarted T)
  (setvar "CMDECHO" 0)
  (setvar "REGENMODE" 0)

  ;; Mo khoa tam tat ca cac Layer dang bi Lock de bat lai Viewport khong bi loi
  (vlax-for lyr layers
    (if (= (vla-get-Lock lyr) :vlax-true)
      (progn
        (setq lockedLayers (cons lyr lockedLayers))
        (vla-put-Lock lyr :vlax-false)
      )
    )
  )

  ;; --- Vong lap xu ly tung Layout ---
  (foreach pair layPairs
    (setq tabOrd  (car pair)
          layName (cdr pair)
          oldLay  (vla-Item layouts layName)
    )
    (princ (strcat "\nDang lam sach Layout [" (itoa tabOrd) "]: " layName "..."))

    ;; 1. Doc toan bo thong so in tu Layout cu
    (setq oldPlotType (vl-catch-all-apply 'vla-get-PlotType (list oldLay))
          oldRot      (vl-catch-all-apply 'vla-get-PlotRotation (list oldLay))
          oldCenter   (vl-catch-all-apply 'vla-get-CenterPlot (list oldLay))
          oldOrigin   (vl-catch-all-apply 'vla-get-PlotOrigin (list oldLay))
          oldUseStd   (vl-catch-all-apply 'vla-get-UseStandardScale (list oldLay))
          oldStdScale (vl-catch-all-apply 'vla-get-StandardScale (list oldLay))
          oldUnits    (vl-catch-all-apply 'vla-get-PaperUnits (list oldLay))
          oldPlotLW   (vl-catch-all-apply 'vla-get-PlotWithLineweights (list oldLay))
          oldScaleLW  (vl-catch-all-apply 'vla-get-ScaleLineweights (list oldLay))
          oldShowPS   (vl-catch-all-apply 'vla-get-ShowPlotStyles (list oldLay))
          oldW nil oldH nil pt1 nil pt2 nil p1 nil p2 nil hasWin nil num nil den nil
    )

    (vl-catch-all-apply 'vla-GetPaperSize (list oldLay 'oldW 'oldH))

    (if (= oldPlotType acWindow)
      (progn
        (vl-catch-all-apply 'vla-GetWindowToPlot (list oldLay 'pt1 'pt2))
        (setq p1 (_sa->list pt1)
              p2 (_sa->list pt2)
        )
        (if (and p1 p2 (> (distance p1 p2) 1e-4))
          (setq hasWin T
                dx (abs (- (car p2) (car p1)))
                dy (abs (- (cadr p2) (cadr p1)))
          )
        )
      )
    )

    (if (= oldUseStd :vlax-false)
      (vl-catch-all-apply 'vla-GetCustomScale (list oldLay 'num 'den))
    )

    ;; 2. Doi ten Layout cu sang ten tam khong trung & tao Layout moi sach
    (setq idx 1 tmpName (strcat "OLD_TMP_" layName))
    (while (not (vl-catch-all-error-p (vl-catch-all-apply 'vla-Item (list layouts tmpName))))
      (setq tmpName (strcat "OLD_TMP_" (itoa idx) "_" layName)
            idx (1+ idx)
      )
    )
    (vla-put-Name oldLay tmpName)

    (setq newLay (vla-Add layouts layName))
    (setvar "CTAB" layName)
    (vl-catch-all-apply 'vla-put-MSpace (list doc :vlax-false))

    ;; Xoa Viewport mac dinh tu sinh ra (giu lai khung giay goc DXF 69 = 1)
    (setq newBlk (vla-get-Block newLay))
    (vlax-for obj newBlk
      (if (not (and (= (vla-get-ObjectName obj) "AcDbViewport")
                    (= (cdr (assoc 69 (entget (vlax-vla-object->ename obj)))) 1)))
        (vl-catch-all-apply 'vla-Delete (list obj))
      )
    )

    ;; 3. Gom doi tuong tu Layout cu & ghi nhan trang thai bat/tat cua tung Viewport
    (setq oldBlk (vla-get-Block oldLay)
          objList nil
          vpFlags nil
    )
    (vlax-for obj oldBlk
      (setq ent (entget (vlax-vla-object->ename obj)))
      (if (not (and (= (vla-get-ObjectName obj) "AcDbViewport")
                    (= (cdr (assoc 69 ent)) 1)))
        (progn
          (setq objList (cons obj objList))
          (setq d90 (cdr (assoc 90 ent)))
          (setq vpFlags
            (cons
              (and (= (vla-get-ObjectName obj) "AcDbViewport")
                   (or (null d90) (zerop (logand 131072 d90))))
              vpFlags
            )
          )
        )
      )
    )

    ;; Copy toan bo doi tuong (ActiveX) va bat lai dung cac Viewport dang bat
    (if objList
      (progn
        (setq objList (reverse objList)
              vpFlags (reverse vpFlags)
              sa (vlax-make-safearray vlax-vbObject (cons 0 (1- (length objList))))
        )
        (vlax-safearray-fill sa objList)
        (setq copiedVar (vl-catch-all-apply 'vla-CopyObjects (list doc sa newBlk)))
        (if (not (vl-catch-all-error-p copiedVar))
          (mapcar
            '(lambda (newObj isOn)
               (if isOn
                 (vl-catch-all-apply 'vla-put-ViewportOn (list newObj :vlax-true))
               )
             )
            (_sa->list copiedVar)
            vpFlags
          )
        )
      )
    )

    ;; 4. Thiet lap may in, don vi mm, kho giay, CTB (kem kiem tra ton tai)
    (vl-catch-all-apply 'vla-RefreshPlotDeviceInfo (list newLay))
    (if (and (not warnPlotter)
             (not (_has-item plotter (vl-catch-all-apply 'vla-GetPlotDeviceNames (list newLay)))))
      (progn
        (princ (strcat "\n[Canh bao] Khong tim thay may in: " plotter))
        (setq warnPlotter T)
      )
    )
    (vl-catch-all-apply 'vla-put-ConfigName (list newLay plotter))
    (vl-catch-all-apply 'vla-RefreshPlotDeviceInfo (list newLay))

    (vl-catch-all-apply 'vla-put-PaperUnits (list newLay acMillimeters))

    (if (and (not warnPaper)
             (not (_has-item paper (vl-catch-all-apply 'vla-GetCanonicalMediaNames (list newLay)))))
      (progn
        (princ (strcat "\n[Canh bao] Khong tim thay kho giay: " paper))
        (setq warnPaper T)
      )
    )
    (vl-catch-all-apply 'vla-put-CanonicalMediaName (list newLay paper))

    (if (= (getvar "PSTYLEMODE") 1)
      (progn
        (if (and (not warnCtb)
                 (not (_has-item ctb (vl-catch-all-apply 'vla-GetPlotStyleTableNames (list newLay)))))
          (progn
            (princ (strcat "\n[Canh bao] Khong tim thay file net in: " ctb))
            (setq warnCtb T)
          )
        )
        (vl-catch-all-apply 'vla-put-StyleSheet (list newLay ctb))
      )
    )

    (vl-catch-all-apply 'vla-put-PlotWithPlotStyles (list newLay :vlax-true))
    (if (not (vl-catch-all-error-p oldPlotLW))
      (vl-catch-all-apply 'vla-put-PlotWithLineweights (list newLay oldPlotLW))
    )
    (if (not (vl-catch-all-error-p oldScaleLW))
      (vl-catch-all-apply 'vla-put-ScaleLineweights (list newLay oldScaleLW))
    )
    (if (not (vl-catch-all-error-p oldShowPS))
      (vl-catch-all-apply 'vla-put-ShowPlotStyles (list newLay oldShowPS))
    )

    ;; 5. Dat PlotType TRUOC CenterPlot va Scale
    (setq fallbackExtents nil curPlotType nil)
    (cond
      ((and (= oldPlotType acWindow) hasWin)
       (vl-catch-all-apply 'vla-SetWindowToPlot (list newLay (_list->sa2d p1) (_list->sa2d p2)))
       (vl-catch-all-apply 'vla-put-PlotType (list newLay acWindow))
       (setq curPlotType acWindow)
      )
      ((and (numberp oldPlotType) (/= oldPlotType acWindow))
       (vl-catch-all-apply 'vla-put-PlotType (list newLay oldPlotType))
       (setq curPlotType oldPlotType)
      )
      (T
       ;; Layout cu la Window nhung toa do bi hong -> tu chuyen Extents + Fit
       (vl-catch-all-apply 'vla-put-PlotType (list newLay acExtents))
       (setq curPlotType acExtents fallbackExtents T)
       (princ " (Window cu loi -> tam chuyen Extents/Fit)")
      )
    )

    ;; 6. Tu dong dong bo huong giay (0 / 90 do) theo kho giay moi
    (setq newW nil newH nil targetRot ac0degrees)
    (vl-catch-all-apply 'vla-GetPaperSize (list newLay 'newW 'newH))
    (if (and (numberp newW) (numberp newH) (> newW 0.0) (> newH 0.0))
      (progn
        (setq paperLand (> newW newH))
        (cond
          ((and hasWin (> dx 1e-4) (> dy 1e-4))
           (setq targetRot (if (eq (> dx dy) paperLand) ac0degrees ac90degrees))
          )
          ((and (numberp oldW) (numberp oldH) (> oldW 0.0) (> oldH 0.0) (numberp oldRot))
           (setq oldEffLand (if (member oldRot (list ac0degrees ac180degrees))
                              (> oldW oldH)
                              (> oldH oldW)))
           (setq targetRot (if (eq oldEffLand paperLand) ac0degrees ac90degrees))
          )
          ((numberp oldRot) (setq targetRot oldRot))
        )
      )
      (if (numberp oldRot) (setq targetRot oldRot))
    )
    (vl-catch-all-apply 'vla-put-PlotRotation (list newLay targetRot))

    ;; 7. Khoi phuc can giua (CenterPlot / PlotOrigin) va ty le in (Scale)
    (if fallbackExtents
      (progn
        (vl-catch-all-apply 'vla-put-CenterPlot (list newLay :vlax-true))
        (vl-catch-all-apply 'vla-put-UseStandardScale (list newLay :vlax-true))
        (vl-catch-all-apply 'vla-put-StandardScale (list newLay acScaleToFit))
      )
      (progn
        (if (/= curPlotType acLayout)
          (if (= oldCenter :vlax-true)
            (vl-catch-all-apply 'vla-put-CenterPlot (list newLay :vlax-true))
            (progn
              (vl-catch-all-apply 'vla-put-CenterPlot (list newLay :vlax-false))
              (if (and oldOrigin (not (vl-catch-all-error-p oldOrigin)))
                (vl-catch-all-apply 'vla-put-PlotOrigin (list newLay oldOrigin))
              )
            )
          )
          (if (and oldOrigin (not (vl-catch-all-error-p oldOrigin)))
            (vl-catch-all-apply 'vla-put-PlotOrigin (list newLay oldOrigin))
          )
        )

        (if (= oldUseStd :vlax-true)
          (progn
            (vl-catch-all-apply 'vla-put-UseStandardScale (list newLay :vlax-true))
            (if (and (numberp oldStdScale)
                     (not (and (= curPlotType acLayout) (= oldStdScale acScaleToFit))))
              (vl-catch-all-apply 'vla-put-StandardScale (list newLay oldStdScale))
            )
          )
          (if (and (numberp num) (numberp den) (> num 0.0) (> den 0.0))
            (progn
              ;; Quy doi ty le neu layout cu dung Inch
              (if (= oldUnits acInches) (setq num (* num 25.4)))
              (vl-catch-all-apply 'vla-put-UseStandardScale (list newLay :vlax-false))
              (vl-catch-all-apply 'vla-SetCustomScale (list newLay num den))
            )
          )
        )
      )
    )

    (vl-catch-all-apply 'vla-RefreshPlotDeviceInfo (list newLay))
    (vl-catch-all-apply 'vla-ZoomExtents (list acadObj))

    ;; 8. Xoa Layout cu bi loi va tra lai dung vi tri TabOrder goc
    (vl-catch-all-apply 'vla-Delete (list oldLay))
    (vl-catch-all-apply 'vla-put-TabOrder (list newLay tabOrd))
    (setq doneCount (1+ doneCount))
  )

  (_restore-env)
  (princ (strcat "\nHoan tat! Da lam sach " (itoa doneCount) " Layout."))
  (princ)
)

(prompt "\nTGIRR CAD LISP: Da nap lenh FIXLAYOUT (lam sach va khoi phuc page setup Layout).")
(princ)
