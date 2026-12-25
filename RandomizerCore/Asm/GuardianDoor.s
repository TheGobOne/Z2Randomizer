; Guardian doors: a locked door that no key opens. It opens when its guardian dies.
; The randomizer appends GuardianRoomTable: one byte per palace map (64 maps for each of
; world 3, 4 and 5). 0 = ordinary room. Otherwise (door page << 6) | guardian enemy id.
; Link never enters from behind the door, so only the guardian's side is handled.

.include "z2r.inc"

ENEMY_LOCKED_DOOR = $02
SPRITE_PALETTE_GOLD = $01
SPRITE_PALETTE_RED = $02

.segment "PRG7"
bank7_Clear_Item_Presence_Bit := $c295  ; X = page. Clobbers A, Y, zp_00, zp_01.

.org $d9da
    jsr GuardianDoorKeyCheck    ; was lda HaveMagicKey

.org $dcbf
    jmp GuardianKillCheck       ; was inc EnemyStatus,x : rts

.org $f172
    jsr GuardianDoorPalette     ; was lda #$01 : sta SpriteAttributes,y
    nop
    nop

.reloc
; Out: A = table row for the current room (Z set when it is not a guardian room). Clobbers X.
GuardianRow:
    lda WorldNumber
    sec
    sbc #3
    cmp #3
    bcs @None                   ; towns, caves and the overworld
    asl
    asl
    asl
    asl
    asl
    asl
    ora MapNumber
    tax
    lda GuardianRoomTable,x
    rts
@None:
    lda #0
    rts

.reloc
; Runs where a door that was just touched would check the Magic Key and the key count.
GuardianDoorKeyCheck:
    txa
    pha
    jsr GuardianRow
    beq @Normal
    pla                         ; guardian door: keys do nothing. Leave the door routine
    tax                         ; the way its own rts does (drop our return address).
    pla
    pla
    rts
@Normal:
    pla
    tax
    lda HaveMagicKey
    rts

.reloc
; Runs once when an enemy's explosion starts. Opens the door when the guardian dies.
GuardianKillCheck:
    inc EnemyStatus,x
    pha
    txa
    pha
    tya
    pha
    lda zp_00
    pha
    lda zp_01
    pha
    jsr GuardianRow
    beq @Done
    sta zp_00
    and #$3f
    ldx EnemyIndex
    cmp Enemy0Type,x
    bne @Done                   ; some other enemy died
    lda zp_00
    lsr
    lsr
    lsr
    lsr
    lsr
    lsr
    tax
    jsr bank7_Clear_Item_Presence_Bit   ; the door stays open if Link leaves and returns
    ldx #5
@Find:
    lda Enemy0Type,x
    cmp #ENEMY_LOCKED_DOOR
    bne @Next
    lda EnemyStatus,x
    beq @Next
    lda Enemy0State2,x
    bne @Next
    inc Enemy0State2,x          ; start the opening animation
    lda #$80
    sta ComplexSfxToPlay
@Next:
    dex
    bpl @Find
@Done:
    pla
    sta zp_01
    pla
    sta zp_00
    pla
    tay
    pla
    tax
    pla
    rts

.reloc
; Runs where the door picks its sprite palette: red in guardian rooms, gold otherwise.
GuardianDoorPalette:
    txa
    pha
    jsr GuardianRow
    beq @Gold
    lda #SPRITE_PALETTE_RED
    bne @Store
@Gold:
    lda #SPRITE_PALETTE_GOLD
@Store:
    sta SpriteAttributes,y
    pla
    tax
    lda SpriteAttributes,y      ; the two stores that follow use A
    rts
