; Guardian doors: a red locked door that no key opens. It opens when its guardian dies.
; The guardian's death only clears the item-presence bit of the door's page. The door itself
; sees the cleared bit and opens once it is on screen. If Link leaves first, it is simply gone.
;
; The randomizer defines GUARDIAN_ROOM_COUNT and appends two lists with one byte per guardian room,
; once for each palace bank:
; GuardianRoomKeys: (world - 3) << 6 | map
; GuardianRoomIds: $ff for every other room, then the guardian's enemy id, or BOSS_ID when the
; room's boss is the guardian.
; An id of GATE_ID + n is the blue gate in the gauntlet: it opens when the n rooms of GauntletMaps are cleared.
; GAUNTLET_GATES is defined when the rom has it.
; Link never enters from behind the door, so only the guardian's side is handled.
; Banks 0 and 7 are nearly full in Mario mode, so everything that can live in the palace banks does.

.include "z2r.inc"

BOSS_ID = $3f                   ; matches no enemy
GATE_ID = $40
SPRITE_PALETTE_GOLD = $01
SPRITE_PALETTE_RED = $02
SPRITE_PALETTE_BLUE = $03
TILE_DOOR_PLAIN = $74           ; the door's top and bottom tile. The middle tile has a keyhole.
; Screen columns where the player can see the door open.
OPEN_LEFT = $10
OPEN_RIGHT = $f1                ; a door in the last column of a room stays at $f0

; The closed door stops Link 20 or more pixels short of its X when he comes from the left, but up to
; 4 pixels past it when he comes from the right. Halfway between tells which side he is on.
LINK_DOOR_MIDDLE = 11

RoomDoorPosition := $0758       ; the room's locked door: page << 4 | tile. 0 = none

; Both take X = page and clobber A, Y, zp_00, zp_01.
ClearItemPresenceBitXInRoom := $c295
CheckItemPresenceBitXInRoom := $c2a6    ; Z set when the bit is clear

; Runs when the room data's locked door is read. Looks the room up and sets GuardianId.
.macro FIND_GUARDIAN RoomKeys, RoomIds
    .local Find, Found
    lda WorldNumber             ; 3, 4, 5 becomes $00, $40, $80
    sec
    sbc #3
    lsr
    ror
    ror
    ora MapNumber
    ldx #GUARDIAN_ROOM_COUNT
Find:
    cmp RoomKeys - 1,x
    beq Found
    dex
    bne Find
Found:
    lda RoomIds,x               ; X = 0 when the room is not listed
    sta GuardianId
    lda $010a
    rts
.endmacro

.segment "PRG4"                 ; palaces 1 to 6
.org $8245
    jsr GuardianLookupPRG4      ; was lda $010a
.reloc
GuardianLookupPRG4:
    FIND_GUARDIAN GuardianRoomKeysPRG4, GuardianRoomIdsPRG4

.segment "PRG5"                 ; Great Palace
.org $8256
    jsr GuardianLookupPRG5      ; was lda $010a
.reloc
GuardianLookupPRG5:
    FIND_GUARDIAN GuardianRoomKeysPRG5, GuardianRoomIdsPRG5

.segment "PRG0"
.org $91c1
    jsr GuardianSpellFlags      ; was lda $6df9,y (the Spell spell skips enemies with bit 4 set)

.segment "PRG7"

.org $d9da
    jsr GuardianDoorKeyCheck    ; was lda HaveMagicKey

.org $dcbf
    jmp GuardianKillCheck       ; was inc EnemyStatus,x : rts

.org $de15
    jsr GuardianBossDefeated    ; was jsr $de20 (the boss's explosion is over: its item appears)

.org $f172
    jsr GuardianDoorDraw        ; was lda #$01 : sta SpriteAttributes,y
    ldx EnemyIndex

.reloc
; Runs where a door that was just touched would check the Magic Key and the key count.
GuardianDoorKeyCheck:
    lda GuardianId
    bmi @Normal
    pla                         ; keys do nothing here. Leave the door routine the way
    pla                         ; its own rts does (drop our return address).
    rts
@Normal:
    lda HaveMagicKey
    rts

.reloc
; Runs once per enemy, when its explosion ends. Compares the enemy in the room data,
; because the Spell spell changes Enemy0Type.
GuardianKillCheck:
    inc EnemyStatus,x
    ldy Enemy0DataIndex,x
    bmi GuardianRts             ; not from the room data
    iny
    lda (EnemyDataPtr),y        ; x bits, enemy id
    and #$3f
; In: A = the dead enemy's id, or BOSS_ID.
GuardianDied:
    cmp GuardianId
    bne GuardianRts
    lda RoomDoorPosition
    beq GuardianRts             ; no door here: GuardianId is left over from another room
    lsr
    lsr
    lsr
    lsr
    tax
    jsr ClearItemPresenceBitXInRoom
    ldx EnemyIndex
GuardianRts:
    rts

.reloc
; Runs where the Spell spell looks up an enemy's flags. Y = the enemy's type.
; The guardian gets the "immune" bit, so the spell cannot turn it into another enemy.
GuardianSpellFlags:
    lda RoomDoorPosition
    beq @Normal                 ; no door here: GuardianId is left over from another room
    cpy GuardianId
    bne @Normal
    lda #$10
    rts
@Normal:
    lda $6df9,y
    rts

.reloc
; Runs where a defeated boss turns into its item.
GuardianBossDefeated:
    lda #BOSS_ID
    jsr GuardianDied
    jmp $de20                   ; the call this hook replaced

.reloc
; Runs each frame the door is drawn, where it picks its sprite palette. Y = sprite index.
; Out: A = palette (the two stores that follow use it).
; The game always puts a locked door in slot 1.
GuardianDoorDraw:
    lda #SPRITE_PALETTE_GOLD
    bit GuardianId
    bmi @Store
    lda #TILE_DOOR_PLAIN
    sta SpriteTilenumber,y
    tya
    pha
.ifdef GAUNTLET_GATES
    bvc @Check                  ; bit 6 of GuardianId is set for a gate
    jsr OpenGauntletGate
@Check:
.endif
    ldx Enemy1XPositionHi
    jsr CheckDoorBit
    bne @Closed
    lda Enemy1State2
    bne @Red                    ; already opening
    lda EnemyXScreenPosition
    sec
    sbc #OPEN_LEFT
    cmp #OPEN_RIGHT - OPEN_LEFT
    bcs @Red
    inc Enemy1State2            ; start the opening animation
    lda #$80
    sta ComplexSfxToPlay
    bne @Red
; Enemies walk through locked doors. While the door is closed, a guardian that ends up behind it
; is put back in the doorway, where Link can reach him.
@Closed:
    lda LinkXPosition
    sec
    sbc Enemy1XPositionLo
    tay
    lda LinkXPositionHi
    sbc Enemy1XPositionHi
    cpy #<-LINK_DOOR_MIDDLE
    adc #0
    sta zp_01                   ; bit 7 set when Link is left of the door
    ldx #6
@Next:
    lda Enemy0Type - 1,x        ; X counts from Link: 1 = enemy slot 0
    cmp GuardianId
    bne @Skip
    lda LinkXPosition,x
    cmp Enemy1XPositionLo
    lda LinkXPositionHi,x
    sbc Enemy1XPositionHi
    ror                         ; bit 7 set when he is at or right of the door
    eor zp_01
    bmi @Skip
    lda Enemy1XPositionLo
    sta LinkXPosition,x
    lda Enemy1XPositionHi
    sta LinkXPositionHi,x
@Skip:
    dex
    bne @Next
@Red:
    pla
    tay
    lda #SPRITE_PALETTE_RED
.ifdef GAUNTLET_GATES
    bit GuardianId              ; bit 6 is set for a gate
    bvc @Store
    lda #SPRITE_PALETTE_BLUE
.endif
@Store:
    sta SpriteAttributes,y
    rts

.ifndef GAUNTLET_GATES
CheckDoorBit = CheckItemPresenceBitXInRoom
.else
; The gate, a jar and a fairy are on the room's only screen, and taking one of those clears the screen's bit.
; So the gate uses the bit of a screen that the room does not have.
GATE_PAGE = 3
.reloc
; In: X = the door's page. Z set when the door is open for good.
CheckDoorBit:
    bit GuardianId
    bmi @Check
    bvc @Check
    ldx #GATE_PAGE
@Check:
    jmp CheckItemPresenceBitXInRoom

.segment "PRG0"
.org $9106
    jsr CheckDoorBit            ; was jsr CheckItemPresenceBitXInRoom (the door only appears when its bit is set)

.segment "PRG5"                 ; mapped while the gate is drawn
.import GauntletMaps
.reloc
; Clears a gate's bit once its bosses are dead. A boss room is cleared when the bit of
; page 1, where the boss is, is clear: Link has taken what the boss dropped.
OpenGauntletGate:
    lda GuardianId
    and #GATE_ID - 1
    tay
@Next:
    lda GauntletMaps - 1,y
    lsr
    tax
    lda #$40                    ; page 1 of an even map
    bcc @Test
    lda #$04                    ; page 1 of an odd map
@Test:
    and ItemPresenceBitsGP,x
    bne @Done
    dey
    bne @Next
    ldx #GATE_PAGE
    jmp ClearItemPresenceBitXInRoom
@Done:
    rts
.endif
