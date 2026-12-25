; Gauntlet Great Palace: rooms with a boss from palaces 1 to 6.
;
; Those bosses live in bank 4, and the Great Palace uses bank 5. ROM.BuildGauntletBossBank
; puts a harder copy of bank 4 in GAUNTLET_PRG_BANK. While a gauntlet boss room spawns and
; runs its enemies, that copy is mapped. All other code still sees bank 5.
;
; The randomizer defines GAUNTLET_PRG_BANK, GAUNTLET_ROOM_COUNT, GAUNTLET_HORSEHEAD_ROW, GAUNTLET_HELMETHEAD_ROW,
; GAUNTLET_CAROCK_ROW and GAUNTLET_REBONACK_ROW, and DARK_LINK_MAP when Dark Link fights before Thunderbird.
; It appends three lists. Row 1 is the first gauntlet boss room, row 0 is any other room:
; GauntletMaps: the room's map number (starts at row 1)
; GauntletSpriteBanks: the boss palace's sprite bank 4, the first of the boss's two 1 KB banks (starts at row 1)
; GauntletEnemyTables: high byte of the room's enemy tables (starts at row 0)

.include "z2r.inc"
.import SwapPRG, SwapToSavedPRG, CheckToOverwriteChrBank
.export LoadGauntletSpriteBanks
.export IsGauntletRoom, IsNotThunderbird
.export GauntletMaps

SpawnEnemy := $d625
RunEnemies := $d5a7
LifeDamageTable := $e2ae
ENEMY_TABLES = $6d00
ENEMY_TABLES_SIZE = $2a1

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
    jsr SwapToEnemyPRG
    jsr FindGauntletRow
    lda GauntletEnemyTables,y
    sta zp_01
    lda #>ENEMY_TABLES
    sta zp_03
    ldy #0
    sty zp_00
    sty zp_02
    ldx #>ENEMY_TABLES_SIZE
@Page:
    lda (zp_00),y
    sta (zp_02),y
    iny
    bne @Page
    inc zp_01
    inc zp_03
    dex
    bne @Page
@Rest:
    lda (zp_00),y
    sta (zp_02),y
    iny
    cpy #<ENEMY_TABLES_SIZE
    bne @Rest
    jsr SwapToSavedPRG
@Done:
    lda $075a           ; the instruction replaced by the hook
    rts

; Bosses.s jumps here right after the room's sprite banks are set.
.reloc
LoadGauntletSpriteBanks:
    jsr FindGauntletRow
    beq @Normal
    ldx GauntletSpriteBanks - 1,y
    stx SpChrBank4Reg
    inx
    stx SpChrBank5Reg
    inx
    stx SpChrBank6Reg
    ; The boss's palace also has tiles in sprite banks 1 to 3 (Gooma's legs and mace, Carock's beam).
    ; Bank 0 stays: it holds Link, and in Mario mode it is not ours to change.
    dex
    dex
    dex
    stx SpChrBank3Reg
    dex
    stx SpChrBank2Reg
    dex
    stx SpChrBank1Reg
    ; An MMC5 quirk: a background bank has to be written after the sprite banks.
    lda CurrentCHRBank
    asl
    asl
    adc #4              ; carry is clear
    sta BgChrBank0Reg
@Normal:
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

; Horsehead does double damage. In Helmethead's room, so do projectiles (his spit and the flying heads').
; In Carock's room, projectiles (his beams) do 1.5x damage.
.org $e326
    jsr LoadDamage
.reloc
LoadDamage:
    lda LifeDamageTable,y
    pha
    jsr FindGauntletRow
    cmp #GAUNTLET_HORSEHEAD_ROW
    beq @Double
    cmp #GAUNTLET_CAROCK_ROW
    beq @Carock
    cmp #GAUNTLET_HELMETHEAD_ROW
    bne @Normal
    lda $0c             ; bit 7 is set for a projectile, see ProjectileDamage
    bpl @Normal
@Double:
    pla
    asl
    bcc @Done
    lda #$ff
@Done:
    rts
@Normal:
    pla
    rts
@Carock:
    lda $0c
    bpl @Normal
    pla
    sta $0c             ; free to use: the caller stores the final damage there
    lsr
    clc
    adc $0c             ; damage + damage / 2
    bcc @Done
    lda #$ff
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
; clink and bounces Link. Link's state $80 is 9 during a downstab and $0b is 0 for a sword hit.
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
