; Shuffle Item Guardians: any boss from palaces 1 to 6 can guard an item in any of those palaces.
;
; The code of all six bosses is in bank 4, which is mapped in all six palaces. Two things belong to the
; boss's own palace, and this patch brings them to the item room:
; - The enemy tables (health, code pointers and so on). Palaces 1, 2 and 5 have one set and 3, 4 and 6 another.
; - The graphics.
;
; The randomizer appends two lists with one byte per item room:
; ShuffledGuardianKeys: (world - 3) << 6 | map
; ShuffledGuardianBosses: 0 for every other room, then the boss (1 = Horsehead to 6 = Barba)
; It defines SHUFFLED_GUARDIAN_COUNT and appends ShuffledGuardianSpriteBanks: for each boss, sprite bank 6 of its palace.

.include "z2r.inc"
.export FindShuffledGuardian, LoadShuffledGuardianSprites

VanillaStartPalaceRoom := $8167
ENEMY_TABLES = $6d00
ENEMY_TABLES_SIZE = $2a1

.segment "PRG7"
; Vanilla loads the enemy tables once, when Link enters the palace. Load them for each room of palaces 1 to 6.
; This jump table runs code from bank 4 at the start of each room, so bank 7 needs no new code.
.org $c825                      ; worlds 3 and 4
    .word StartPalaceRoom, StartPalaceRoom    ; were VanillaStartPalaceRoom

.segment "PRG4"
.reloc
; Out: A = the boss that guards this room's item, with Z set when there is none. X = EnemyIndex. Keeps Y.
; No room of the Great Palace is in the list, so the Gauntlet's copy of this bank never finds one.
FindShuffledGuardian:
    lda WorldNumber             ; 3, 4, 5 becomes $00, $40, $80
    sec
    sbc #3
    lsr
    ror
    ror
    ora MapNumber
    ldx #SHUFFLED_GUARDIAN_COUNT
@Find:
    cmp ShuffledGuardianKeys - 1,x
    beq @Found
    dex
    bne @Find
@Found:
    lda ShuffledGuardianBosses,x
    ldx EnemyIndex
    cmp #0
    rts

.reloc
; High bytes of the enemy tables, by world number and by boss.
PalaceEnemyTables:
    .byte $94, $a9
BossEnemyTables:
    .byte $94, $94, $a9, $a9, $94, $a9
StartPalaceRoom:
    jsr FindShuffledGuardian
    beq @Palace
    tay
    lda BossEnemyTables - 1,y
    bne @Load
@Palace:
    ldy WorldNumber
    lda PalaceEnemyTables - 3,y
@Load:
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
    jmp VanillaStartPalaceRoom

.reloc
; Loads banks 1 to 6 of the boss's palace: the boss is in 4 and 5, and 1 to 3 have tiles too (Gooma's legs and mace,
; Carock's beam). Bank 0 holds Link or Mario. Runs each frame until the fight starts and not when the boss spawns: a
; boss near the entrance spawns one frame before the game sets the sprite banks of the palace. Out: X = EnemyIndex.
LoadShuffledGuardianSprites:
    jsr FindShuffledGuardian
    beq @Done
    tay
    ldx ShuffledGuardianSpriteBanks - 1,y
    ldy #5
@Next:
    txa
    sta SpChrBank1Reg,y
    dex
    dey
    bpl @Next
    ; An MMC5 quirk: a background bank has to be written after the sprite banks.
    lda CurrentCHRBank
    asl
    asl
    adc #4                      ; carry is clear
    sta BgChrBank0Reg
    ldx EnemyIndex
@Done:
    rts
