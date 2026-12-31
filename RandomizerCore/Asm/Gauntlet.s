; Gauntlet Great Palace: rooms with a boss from palaces 1 to 6.
;
; Those bosses live in bank 4, and the Great Palace uses bank 5. ROM.BuildGauntletBossBank
; puts a harder copy of bank 4 in GAUNTLET_PRG_BANK. While a gauntlet boss room spawns and
; runs its enemies, that copy is mapped. All other code still sees bank 5.
;
; The randomizer defines GAUNTLET_PRG_BANK, GAUNTLET_ROOM_COUNT, GAUNTLET_HORSEHEAD_ROW, GAUNTLET_HELMETHEAD_ROW,
; GAUNTLET_CAROCK_ROW, GAUNTLET_REBONACK_ROW, GAUNTLET_DARK_LINK_MAP, GAUNTLET_STATUE_CHR_BANK and GAUNTLET_HUB_CHR_BANK, and DARK_LINK_MAP when
; Dark Link fights before Thunderbird. It appends BrickPaletteTiles (see the statue) and three lists.
; Row 1 is the first gauntlet boss room, row 0 is any other room:
; GauntletMaps: the room's map number (starts at row 1)
; GauntletSpriteBanks: the boss palace's sprite bank 6 (starts at row 1). The boss is in the two 1 KB banks before it
; GauntletEnemyTables: high byte of the room's enemy tables (starts at row 0)

.include "z2r.inc"
.import SwapPRG, SwapToSavedPRG, CheckToOverwriteChrBank, RestoreBgChrBank
.export LoadGauntletSpriteBanks
.export IsGauntletRoom, IsNotThunderbird
.export GauntletMaps

SpawnEnemy := $d625
RunEnemies := $d5a7
LifeDamageTable := $e2ae
ENEMY_TABLES = $6d00
ENEMY_TABLES_SIZE = $2a1
StatueInRoom := PreviousRegionNumber ; unused in the randomizer. CHR bank to load into BgChrBank0Reg for the room, or 0

.segment "PRG7"

; Y = the room's row, with Z set for row 0. Keeps X.
.reloc
FindGauntletRow:
    ldy #0
    lda WorldNumber
    cmp #5
    bne @Done
    ldy #GAUNTLET_ROOM_COUNT
@Find:
    lda GauntletMaps - 1,y
    cmp MapNumber
    beq @Done
    dey
    bne @Find
@Done:
    tya
    rts

; Carry clear when enemy X is Thunderbird. Keeps X and Y. Carock and the flying heads are type $22 too.
.reloc
IsNotThunderbird:
    lda WorldNumber
    cmp #5
    bne @Other
    lda EnemyType,x
    cmp #$22
    beq IsGauntletRoom
@Other:
    sec
    rts
; Carry set in a gauntlet boss room. Keeps A, X and Y.
IsGauntletRoom:
    pha
    tya
    pha
    jsr FindGauntletRow
    cmp #1
    pla
    tay
    pla
    rts

; Keeps X.
.reloc
SwapToEnemyPRG:
    jsr FindGauntletRow
    beq @Normal
    lda #GAUNTLET_PRG_BANK
    jmp SwapPRG
@Normal:
    jmp SwapToSavedPRG

; Run the enemies. The caller maps bank 0 afterwards.
.org $d504
    jsr RunEnemiesFromTheirBank
.reloc
RunEnemiesFromTheirBank:
    jsr SwapToEnemyPRG
    jmp RunEnemies

; Spawn the enemies on the first screen while the room is drawn. Their init code runs here.
.org $d132
    jsr SpawnEnemyFromItsBank
.reloc
SpawnEnemyFromItsBank:
    jsr SwapToEnemyPRG
    jsr SpawnEnemy
    jmp SwapToSavedPRG

; Vanilla loads the enemy tables once, when Link enters the palace. Load them for each room.
.org $c53a
    jsr LoadRoomEnemyTables
.reloc
LoadRoomEnemyTables:
    lda WorldNumber
    cmp #5
    bne @Done
    jsr SwapToEnemyPRG  ; leaves Y = gauntlet row (SwapPRG and SwapToSavedPRG keep Y)
    ; The first pass copies the part of a page at the start, the other two copy whole pages.
    ldx GauntletEnemyTables,y
    dex
    stx zp_01
    lda #>ENEMY_TABLES - 1
    sta zp_03
    lda #<ENEMY_TABLES_SIZE
    sta zp_00
    sta zp_02
    ldy #<-ENEMY_TABLES_SIZE
    ldx #>ENEMY_TABLES_SIZE + 1
@Copy:
    lda (zp_00),y
    sta (zp_02),y
    iny
    bne @Copy
    inc zp_01
    inc zp_03
    dex
    bne @Copy
    jsr SwapToSavedPRG
@Done:
    lda $075a           ; the instruction replaced by the hook
    rts

; Bosses.s jumps here right after the room's sprite banks are set.
.reloc
LoadGauntletSpriteBanks:
    jsr FindGauntletRow
    beq @Normal
    ; Load banks 6 to 1. The boss is in 4 and 5, and 1 to 3 have tiles too (Gooma's legs and mace, Carock's beam).
    ; Bank 0 stays: it holds Link, and in Mario mode it is not ours to change.
    ldx GauntletSpriteBanks - 1,y
    ldy #6
@Next:
    txa
    sta SpChrBank1Reg - 1,y
    dex
    dey
    bne @Next ; ends with Y = 0 so @Normal always clears StatueInRoom to 0
    jsr RestoreBgChrBank
@Normal:
    lda StatueInRoom
    beq @NoStatue
    sta BgChrBank0Reg
    sty StatueInRoom ; Y is 0 from FindGauntletRow whenever StatueInRoom is non-zero
@NoStatue:
    jmp CheckToOverwriteChrBank

; Vanilla picks the dying boss's sparks by palace, not by bank. In the wrong bank this jump
; lands in the middle of unrelated code and can freeze the game.
SparksPRG4 := $9a46
SparksPRG5 := $9764
.org $dd2e
    jmp SparksInGreatPalace
.reloc
SparksInGreatPalace:
    jsr FindGauntletRow
    bne @Gauntlet
    jmp SparksPRG5
@Gauntlet:
    jmp SparksPRG4

; Horsehead does 4x damage. Helmethead does 2x (body, flying heads, and projectiles).
; Carock's beams do 2x (body contact stays 1x). Dark Link does 3x. Gooma uses damage class 6 in the boss bank copy.
.org $e326
    jsr LoadDamage
.reloc
LoadDamage:
    lda LifeDamageTable,y
    pha
    lda WorldNumber
    cmp #5
    bne @Normal
    lda MapNumber
    cmp #GAUNTLET_DARK_LINK_MAP
    beq @Triple
    jsr FindGauntletRow
    cmp #GAUNTLET_HORSEHEAD_ROW
    beq @Quad
    cmp #GAUNTLET_HELMETHEAD_ROW
    beq @Double
    bit $0c             ; bit 7 is set for a projectile, see ProjectileDamage
    bpl @Normal
    cmp #GAUNTLET_CAROCK_ROW
    bne @Normal
@Double:
    pla
@Shift:
    asl
    bcs @Max
    rts
@Quad:
    pla
    asl
    bcc @Shift
@Max:
    lda #$ff
    rts
@Triple:
    pla
    sta $0c             ; free to use: the caller stores the final damage there
    asl
    bcs @Max
    adc $0c             ; carry is clear: 2 * damage + damage
    bcs @Max
    rts
@Normal:
    pla
    rts

; The damage routine at $e30d is shared by contact and projectile hits. It keeps the damage class in $0c
; until LoadDamage runs, and shifts it left three times to find the table row, which drops bit 7.
; So a projectile can mark itself there.
.org $e461
    jsr ProjectileDamage
.reloc
ProjectileDamage:
    ora #$80
    jmp $e30d

; Rebonack can't be downstabbed. The sword bounces off, as it does on a shield: the code at $e654 plays the
; clink and bounces Link. Link's state $80 is 9 during a downstab and $0b is 0 for a sword hit. Y is the enemy's
; type. Type 1 is an item, and Link can downstab what Rebonack drops.
; Mario mode has its own code at $e6f3, and the stomp is Mario's main attack, so it still works there.
.ifndef ENABLE_Z2_MARIO
.org $e6f3
    jsr NoDownstabOnRebonack
    nop
.reloc
NoDownstabOnRebonack:
    lda $80
    cmp #$09
    bne @Normal
    lda $0b
    bne @Normal
    cpy #1
    beq @Normal
    tya
    pha
    jsr FindGauntletRow
    cmp #GAUNTLET_REBONACK_ROW
    bne @Other
    pla                 ; Y
    pla                 ; the return address, so $e654 returns from the hit routine as it does there
    pla
    jmp $e654
@Other:
    pla
    tay
@Normal:
    lda $80             ; the instructions replaced by the hook
    cmp #$08
    rts
.endif ; ENABLE_Z2_MARIO

; The fairy floats exactly opposite the dragon head. Room data can only place her in steps of 16 pixels, so add 4 to X
; and Y. She is drawn 10 to 14 pixels below her position, so in the room data she is one row above the head.
.segment "PRG5"
.org $9445
    .word FairyInit
.reloc
FairyInit:
    lda EnemyXPositionLo,x
    ora #4
    sta EnemyXPositionLo,x
    lda EnemyYPositionLo,x
    ora #4
    sta EnemyYPositionLo,x
    rts

; Thunderbird's statue in the gate room is room object 4, five tiles high from its row to row 9. ROM.DrawThunderbirdStatue
; makes its graphics, which replace the room's first background bank (only the dragon head uses that one). Its 15 tile
; codes run down the three columns. They follow the 17 codes of the brick palette, so the statue has the palace's color.
STATUE_CODE = $51
FOKKA_MIRROR_CODE = $60
GetMapPosition := $c944     ; Y = where the room object is in the map at ($0e)
StoreCodeAndMoveDown := $df56
.org $813b
    .word DrawStatue
.org $814f
    .word DrawMirroredFokka
.org $8502                  ; the tiles of codes $40 to $7f
    .word BrickPaletteTiles
.reloc
DrawStatue:
    ldx #STATUE_CODE
@Column:
    jsr GetMapPosition
@Row:
    txa
    jsr StoreCodeAndMoveDown
    inx
    cpy #$a0
    bcc @Row
    inc $0730               ; the object's column
    cpx #STATUE_CODE + 15
    bne @Column
    lda #GAUNTLET_STATUE_CHR_BANK
    sta StatueInRoom
    rts

.reloc
DrawMirroredFokka:
    jsr GetMapPosition
    lda #FOKKA_MIRROR_CODE
    jsr StoreCodeAndMoveDown
    lda #FOKKA_MIRROR_CODE + 1
    sta ($0e),y
    lda #GAUNTLET_HUB_CHR_BANK
    sta StatueInRoom
    rts

; Codes from the first brick on are solid. The statue's codes come after it, but Link walks past the statue.
.org $8516
    jmp IsSolid
.reloc
IsSolid:
    cmp #STATUE_CODE
    bcc @Compare
    cmp #$80
    bcc @Done
@Compare:
    cmp $834b,y
@Done:
    rts

; Dark Link before Thunderbird. His code counts its steps in $63: 0 waits for Link, 1 to 3 are the fight, 4 is his
; end, 5 to 7 are the Triforce scene that ends the game. In room DARK_LINK_MAP he stops before step 5 and lets Link
; go on. The palace's last room goes from step 0 to step 5.
.ifdef DARK_LINK_MAP
.segment "PRG5"
DarkLinkInit := $9796
DarkLinkWait := $97de
TriforceScene := $9b53
DarkLinkStep := $63
LinkFrozen := $de
bank7_Clear_Item_Presence_Bit := $c295  ; both take X = page
bank7_Test_Item_Presence_Bit := $c2a6

.org $948b
    .word GauntletDarkLinkInit
.reloc
GauntletDarkLinkInit:
    lda MapNumber
    cmp #DARK_LINK_MAP
    bne @Alive
    ldx #0
    jsr bank7_Test_Item_Presence_Bit
    php
    ldx EnemyIndex
    plp
    bne @Alive
    sta EnemyStatus,x           ; A is 0: he is dead
    rts
@Alive:
    jmp DarkLinkInit

.org $97ce
    .word DarkLinkStart         ; step 0
.reloc
DarkLinkStart:
    jsr DarkLinkWait
    lda DarkLinkStep
    beq @Done                   ; Link is not there yet
    lda MapNumber
    cmp #DARK_LINK_MAP
    beq @Done
    lda #5
    sta DarkLinkStep
    lda #$40
    sta $0504                   ; the scene starts when this timer runs out
@Done:
    rts

.org $97d8
    .word DarkLinkEnd           ; step 5
.reloc
DarkLinkEnd:
    lda MapNumber
    cmp #DARK_LINK_MAP
    beq @Defeated
    jmp TriforceScene
@Defeated:
    ldx #0
    stx EnemyStatus             ; Dark Link is always in slot 0
    stx ScrollFrozen
    stx LinkFrozen
    stx $0753                   ; the shadow's palette bits
    lda #$02
    sta TrackToPlay             ; the palace theme, as after a boss key
    lda #$0e
    sta PpuMacroSelector        ; the room's own colors. Step 4 does this too, but not in Mario mode.
    jmp bank7_Clear_Item_Presence_Bit
.endif
