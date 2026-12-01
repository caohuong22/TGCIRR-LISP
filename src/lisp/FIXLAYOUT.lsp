;;; ==========================================================================
;;; TGIRR CAD LISP - LAM SACH & KHOI PHUC LAYOUT (FIXLAYOUT)
;;;
;;; Tao lai tung Layout sach tu Layout cu qua ActiveX de khac phuc loi page
;;; setup / kho giay khi chuyen ban ve giua AutoCAD, GstarCAD va ZWCAD:
;;;   - Chong mat du lieu: chi xoa Layout cu khi CopyObjects thanh cong.
;;;   - Tu do may in PDF co san tren tung CAD (AutoCAD/GstarCAD/ZWCAD).
;;;   - Tu khop dung kho giay A0/A1/A2/A3/A4 theo Layout cu (mac dinh A3)
;;;     tu danh sach CanonicalMediaNames cua chinh host CAD dang chay.
;;;   - Giu trang thai bat/tat va khoa (DisplayLocked) cua tung Viewport,
;;;     tu xoay 0/90 do, giu vung in, ty le va TabOrder.
;;; Tuong thich: AutoCAD, ZWCAD, GstarCAD (100% 7-bit ASCII).
;;; ==========================================================================
(vl-load-com)

(defun c:FIXLAYOUT (/ *error* _sa->list _list->sa2d _find-item _pick-pdf-plotter
                      _detect-paper-tag _pick-paper-media _restore-env
                      _acInches _acMm _ac0 _ac90 _ac180 _acExtents _acWin _acLayout _acFit
                      acadObj doc layouts layers origEcho origRegen origTab lockedLayers
                      undoStarted ctb mode layPairs pair tabOrd layName oldLay newLay tmpName idx
                      plotter paper oldPlotType oldRot oldCenter oldOrigin oldUseStd oldStdScale oldUnits
                      oldPlotLW oldScaleLW oldShowPS oldW oldH pt1 pt2 p1 p2 hasWin dx dy num den
                      oldBlk newBlk ent d90 objList vpFlags vpLocks sa copiedVar
                      newW newH targetRot curPlotType fallbackExtents paperLand oldEffLand
                      paperTag targetDims warnPlotter warnPaper warnCtb doneCount skippedCount)

  ;; Hang so ActiveX du phong cho GstarCAD/ZWCAD (tranh nil neu TLB chua nap het)
  (setq _acInches  (if (numberp acInches) acInches 0)
        _acMm      (if (numberp acMillimeters) acMillimeters 1)
        _ac0       (if (numberp ac0degrees) ac0degrees 0)
        _ac90      (if (numberp ac90degrees) ac90degrees 1)
        _ac180     (if (numberp ac180degrees) ac180degrees 2)
        _acExtents (if (numberp acExtents) acExtents 1)
        _acWin     (if (numberp acWindow) acWindow 4)
        _acLayout  (if (numberp acLayout) acLayout 5)
        _acFit     (if (numberp acScaleToFit) acScaleToFit 0)
        ctb        "monochrome.ctb"
  )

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

  (defun _find-item (name varArr / lst hit)
    (if (and name varArr (not (vl-catch-all-error-p varArr)))
      (progn
        (setq lst (_sa->list varArr))
        (foreach x lst
          (if (and (not hit) (= (strcase x) (strcase name)))
            (setq hit x)
          )
        )
      )
    )
    hit
  )

  ;; Tu do may in PDF co san tren may (uu tien chuan AutoCAD / GstarCAD / ZWCAD)
  (defun _pick-pdf-plotter (varArr / lst cand hit)
    (if (and varArr (not (vl-catch-all-error-p varArr)))
      (progn
        (setq lst (_sa->list varArr))
        (foreach cand '("DWG To PDF.pc3"
                        "DWG To PDF.pc5"
                        "GstarCAD PDF.pc5"
                        "ZWCAD PDF.pc5"
                        "AutoCAD PDF (General Documentation).pc3"
                        "PDFCreator"
                        "Microsoft Print to PDF")
          (if (not hit)
            (foreach x lst
              (if (and (not hit) (= (strcase x) (strcase cand)))
                (setq hit x)
              )
            )
          )
        )
        (if (not hit)
          (foreach x lst
            (if (and (not hit) (wcmatch (strcase x) "*PDF*"))
              (setq hit x)
            )
          )
        )
      )
    )
    hit
  )

  ;; Suy ra kho giay (A0..A4) tu kich thuoc mm cua Layout cu; mac dinh A3
  (defun _detect-paper-tag (w h units / wm hm big small)
    (if (and (numberp w) (numberp h) (> w 1.0) (> h 1.0))
      (progn
        (setq wm (if (= units _acInches) (* w 25.4) w)
              hm (if (= units _acInches) (* h 25.4) h)
              big (max wm hm)
              small (min wm hm)
        )
        (cond
          ((and (> big 1140.0) (< big 1240.0) (> small 800.0) (< small 880.0)) '("A0" "1189" "841"))
          ((and (> big 800.0)  (< big 880.0)  (> small 560.0) (< small 630.0)) '("A1" "841"  "594"))
          ((and (> big 560.0)  (< big 630.0)  (> small 390.0) (< small 450.0)) '("A2" "594"  "420"))
          ((and (> big 390.0)  (< big 450.0)  (> small 270.0) (< small 325.0)) '("A3" "420"  "297"))
          ((and (> big 270.0)  (< big 325.0)  (> small 190.0) (< small 235.0)) '("A4" "297"  "210"))
          (T '("A3" "420" "297"))
        )
      )
      '("A3" "420" "297")
    )
  )

  ;; Tim ten kho giay trong GetCanonicalMediaNames khop dung kho (uu tien full bleed / ISO)
  (defun _pick-paper-media (tag bigStr smallStr varArr / lst hit u hasDim)
    (if (and varArr (not (vl-catch-all-error-p varArr)))
      (progn
        (setq lst (_sa->list varArr))
        (foreach x lst
          (setq u (strcase x))
          (setq hasDim (and (wcmatch u (strcat "*" bigStr "*"))
                            (wcmatch u (strcat "*" smallStr "*"))))
          (if (and (not hit) hasDim (wcmatch u "*FULL*BLEED*") (wcmatch u (strcat "*" tag "*")))
            (setq hit x)
          )
        )
        (if (not hit)
          (foreach x lst
            (setq u (strcase x))
            (setq hasDim (and (wcmatch u (strcat "*" bigStr "*"))
                              (wcmatch u (strcat "*" smallStr "*"))))
            (if (and (not hit) hasDim (wcmatch u "*ISO*"))
              (setq hit x)
            )
          )
        )
        (if (not hit)
          (foreach x lst
            (setq u (strcase x))
            (if (and (not hit)
                     (wcmatch u (strcat "*" bigStr "*"))
                     (wcmatch u (strcat "*" smallStr "*")))
              (setq hit x)
            )
          )
        )
        (if (not hit)
          (foreach x lst
            (setq u (strcase x))
            (if (and (not hit)
                     (or (wcmatch u (strcat "*_" tag "_*"))
                         (wcmatch u (strcat "* " tag " *"))
                         (= u tag)))
              (setq hit x)
            )
          )
        )
      )
    )
    hit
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
  (setq acadObj      (vlax-get-acad-object)
        doc          (vla-get-ActiveDocument acadObj)
        layouts      (vla-get-Layouts doc)
        layers       (vla-get-Layers doc)
        origEcho     (getvar "CMDECHO")
        origRegen    (getvar "REGENMODE")
        origTab      (getvar "CTAB")
        undoStarted  nil
        doneCount    0
        skippedCount 0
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
    (setq targetDims (_detect-paper-tag oldW oldH oldUnits))

    (if (= oldPlotType _acWin)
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

    ;; 3. Gom doi tuong tu Layout cu & ghi nhan trang thai Viewport (bat/tat + khoa)
    (setq oldBlk (vla-get-Block oldLay)
          objList nil
          vpFlags nil
          vpLocks nil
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
          (setq vpLocks
            (cons
              (and (= (vla-get-ObjectName obj) "AcDbViewport")
                   (eq (vl-catch-all-apply 'vla-get-DisplayLocked (list obj)) :vlax-true))
              vpLocks
            )
          )
        )
      )
    )

    ;; Copy toan bo doi tuong (ActiveX) - NEU LOI THI HOAN TAC, KHONG XOA LAYOUT CU
    (setq copiedVar T)
    (if objList
      (progn
        (setq objList (reverse objList)
              vpFlags (reverse vpFlags)
              vpLocks (reverse vpLocks)
              sa (vlax-make-safearray vlax-vbObject (cons 0 (1- (length objList))))
        )
        (vlax-safearray-fill sa objList)
        (setq copiedVar (vl-catch-all-apply 'vla-CopyObjects (list doc sa newBlk)))
        (if (not (vl-catch-all-error-p copiedVar))
          (mapcar
            '(lambda (newObj isOn isLocked)
               (if isOn
                 (vl-catch-all-apply 'vla-put-ViewportOn (list newObj :vlax-true))
               )
               (if isLocked
                 (vl-catch-all-apply 'vla-put-DisplayLocked (list newObj :vlax-true))
               )
             )
            (_sa->list copiedVar)
            vpFlags
            vpLocks
          )
        )
      )
    )

    (if (and objList (vl-catch-all-error-p copiedVar))
      (progn
        (princ (strcat " [BO QUA] CopyObjects loi: " (vl-catch-all-error-message copiedVar) " (giu nguyen Layout cu)."))
        (vl-catch-all-apply 'vla-put-Name (list oldLay layName))
        (vl-catch-all-apply 'vla-Delete (list newLay))
        (setq skippedCount (1+ skippedCount))
      )
      (progn
        ;; 4. Tu do may in PDF, don vi mm, kho giay theo host CAD, CTB
        (vl-catch-all-apply 'vla-RefreshPlotDeviceInfo (list newLay))
        (setq plotter (_pick-pdf-plotter (vl-catch-all-apply 'vla-GetPlotDeviceNames (list newLay))))
        (if plotter
          (vl-catch-all-apply 'vla-put-ConfigName (list newLay plotter))
          (if (not warnPlotter)
            (progn
              (princ "\n[Canh bao] Khong tim thay may in PDF nao tren may.")
              (setq warnPlotter T)
            )
          )
        )
        (vl-catch-all-apply 'vla-RefreshPlotDeviceInfo (list newLay))

        (vl-catch-all-apply 'vla-put-PaperUnits (list newLay _acMm))

        (setq paper (_pick-paper-media
                      (car targetDims) (cadr targetDims) (caddr targetDims)
                      (vl-catch-all-apply 'vla-GetCanonicalMediaNames (list newLay))))
        (if paper
          (vl-catch-all-apply 'vla-put-CanonicalMediaName (list newLay paper))
          (if (not warnPaper)
            (progn
              (princ (strcat "\n[Canh bao] Khong tim thay kho giay " (car targetDims) " tren may in."))
              (setq warnPaper T)
            )
          )
        )

        (if (= (getvar "PSTYLEMODE") 1)
          (progn
            (if (not (_find-item ctb (vl-catch-all-apply 'vla-GetPlotStyleTableNames (list newLay))))
              (if (not warnCtb)
                (progn
                  (princ (strcat "\n[Canh bao] Khong tim thay file net in: " ctb))
                  (setq warnCtb T)
                )
              )
              (vl-catch-all-apply 'vla-put-StyleSheet (list newLay ctb))
            )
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
          ((and (= oldPlotType _acWin) hasWin)
           (vl-catch-all-apply 'vla-SetWindowToPlot (list newLay (_list->sa2d p1) (_list->sa2d p2)))
           (vl-catch-all-apply 'vla-put-PlotType (list newLay _acWin))
           (setq curPlotType _acWin)
          )
          ((and (numberp oldPlotType) (/= oldPlotType _acWin))
           (vl-catch-all-apply 'vla-put-PlotType (list newLay oldPlotType))
           (setq curPlotType oldPlotType)
          )
          (T
           ;; Layout cu la Window nhung toa do bi hong -> tu chuyen Extents + Fit
           (vl-catch-all-apply 'vla-put-PlotType (list newLay _acExtents))
           (setq curPlotType _acExtents fallbackExtents T)
           (princ " (Window cu loi -> tam chuyen Extents/Fit)")
          )
        )

        ;; 6. Tu dong dong bo huong giay (0 / 90 do) theo kho giay moi
        (setq newW nil newH nil targetRot _ac0)
        (vl-catch-all-apply 'vla-GetPaperSize (list newLay 'newW 'newH))
        (if (and (numberp newW) (numberp newH) (> newW 0.0) (> newH 0.0))
          (progn
            (setq paperLand (> newW newH))
            (cond
              ((and hasWin (> dx 1e-4) (> dy 1e-4))
               (setq targetRot (if (eq (> dx dy) paperLand) _ac0 _ac90))
              )
              ((and (numberp oldW) (numberp oldH) (> oldW 0.0) (> oldH 0.0) (numberp oldRot))
               (setq oldEffLand (if (member oldRot (list _ac0 _ac180))
                                  (> oldW oldH)
                                  (> oldH oldW)))
               (setq targetRot (if (eq oldEffLand paperLand) _ac0 _ac90))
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
            (vl-catch-all-apply 'vla-put-StandardScale (list newLay _acFit))
          )
          (progn
            (if (/= curPlotType _acLayout)
              (if (= oldCenter :vlax-true)
                (vl-catch-all-apply 'vla-put-CenterPlot (list newLay :vlax-true))
                (progn
                  (vl-catch-all-apply 'vla-put-CenterPlot (list newLay :vlax-false))
                  (if (and oldOrigin (not (vl-catch-all-error-p oldOrigin)))
                    (vl-catch-all-apply 'vla-put-PlotOrigin (list newLay (_list->sa2d (_sa->list oldOrigin))))
                  )
                )
              )
              (if (and oldOrigin (not (vl-catch-all-error-p oldOrigin)))
                (vl-catch-all-apply 'vla-put-PlotOrigin (list newLay (_list->sa2d (_sa->list oldOrigin))))
              )
            )

            (if (= oldUseStd :vlax-true)
              (progn
                (vl-catch-all-apply 'vla-put-UseStandardScale (list newLay :vlax-true))
                (if (and (numberp oldStdScale)
                         (not (and (= curPlotType _acLayout) (= oldStdScale _acFit))))
                  (vl-catch-all-apply 'vla-put-StandardScale (list newLay oldStdScale))
                )
              )
              (if (and (numberp num) (numberp den) (> num 0.0) (> den 0.0))
                (progn
                  ;; Quy doi ty le neu layout cu dung Inch
                  (if (= oldUnits _acInches) (setq num (* num 25.4)))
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
    )
  )

  (_restore-env)
  (princ (strcat "\nHoan tat! Da lam sach " (itoa doneCount) " Layout"
                 (if (> skippedCount 0) (strcat " (bo qua " (itoa skippedCount) " Layout loi).") ".")))
  (princ)
)

(prompt "\nTGIRR CAD LISP: Da nap lenh FIXLAYOUT (lam sach va khoi phuc page setup Layout).")
(princ)
