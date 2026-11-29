# Queen circlet

The Slorg queen's tiara is a 3D model built and rendered in Blender, then turned into the game's head-attachment
sprites (`Textures/Things/Pawn/Humanlike/HeadAttachments/Slorg/Slorg_QueenCrest_{south,east,north}.png`).
RimWorld doesn't load anything from this folder.

To change it, edit the shape or materials in `circlet.py`, then:

    blender -b -P Art/QueenCirclet/circlet.py -- /tmp/circlet 512
    python Art/QueenCirclet/make_sprites.py /tmp/circlet Textures/Things/Pawn/Humanlike/HeadAttachments/Slorg preview.png

`circlet.py` renders the three facings with an invisible stand-in head that hides the back of the band.
`make_sprites.py` (needs Pillow) shrinks them to 128px, adds the dark outline, and draws a preview on a
stand-in head in the queen's skin colour. The queen wears it as locked headgear: `Defs/ThingDefs/Apparel_QueenTiara.xml` uses these textures as its worn graphic, and `Textures/Things/Item/Slorg_QueenTiara.png` (a crop of the south render) as its item icon.
