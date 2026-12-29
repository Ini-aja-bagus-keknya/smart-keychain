"""
Parametric 3D Enclosure & Showcase Assembly for MIMO Smart Keychain
Hardware envelope:
  - OLED 0.96" SSD1306 I2C (27.3 x 27.3 x 3.0 mm)
  - ESP32-C3 SuperMini (22.5 x 18.0 x 5.8 mm) -> bottom service USB-C cutout
  - TP4056 USB-C Charger HW-373 (26.0 x 17.2 x 4.6 mm) -> right USB-C charging cutout + LED peephole
  - Li-Po 3.7V 300mAh Pouch (30.0 x 25.0 x 5.0 mm) -> dedicated protected back bay
  - TTP223 Touch Sensor HW-763 (15.0 x 11.0 x 1.6 mm) -> top-inner thinned 1.2 mm touch zone
  - 3-Pin Mini Slide Switch SS12D00G3 (8.6 x 4.4 x 4.0 mm) -> left recessed ON/OFF slot
  - 4x M2 Corner Fastening Bosses + Interlocking Perimeter Lip
  - Integrated Top Keychain Lug + Metallic Split Ring (poster cyber-pet aesthetic)

Coordinate convention (upright hero orientation):
  - X: Width  (-32.0 .. +32.0 mm, total 64.0 mm)
  - Y: Depth  (-11.0 Front .. +11.0 Back, total 22.0 mm; split plane at Y = +3.0 mm)
  - Z: Height (  0.0 Bottom .. +44.0 Top, plus keychain lug & split ring above Z = 44.0)
"""

import os
from build123d import *

# =====================================================================
# 1. PARAMETRIC DIMENSIONS (all in mm)
# =====================================================================
CASE_W = 64.0
CASE_H = 44.0
CASE_D = 22.0

Y_FRONT = -CASE_D / 2.0       # -11.0
Y_BACK = CASE_D / 2.0         # +11.0
Y_SPLIT = 4.0                 # Front shell: [-11.0, +4.0], Back cover: [+4.0, +11.0]

WALL_SIDE = 2.2
WALL_FB = 2.2                 # Front & back wall thickness
CORNER_R = 8.0                # Rounded poster-style outer corner radius
EDGE_FILLET = 2.4             # Soft pebble bevel on front & back perimeter

INNER_W = CASE_W - 2.0 * WALL_SIDE   # 59.6
INNER_H = CASE_H - 2.0 * WALL_SIDE   # 39.6
INNER_R = CORNER_R - WALL_SIDE       # 5.8

# Front recessed screen bezel (poster aesthetic)
BEZEL_W = 48.0
BEZEL_H = 30.0
BEZEL_R = 4.5
BEZEL_DEPTH = 1.4             # Front face at Y = -11.0, recess floor at Y = -9.6
LENS_W = 46.6
LENS_H = 28.6
LENS_R = 3.8
LENS_T = 1.0                  # Glass/acrylic front plate Y = -9.6 .. -8.6

# OLED 0.96" active window & PCB
OLED_PCB_W = 27.3
OLED_PCB_H = 27.3
OLED_PCB_T = 1.6
OLED_GLASS_W = 26.0
OLED_GLASS_H = 18.4
OLED_GLASS_T = 1.4
OLED_WIN_W = 24.4
OLED_WIN_H = 14.0
OLED_Z_CENTER = 22.0

# Corner M2 screw bosses (4 corners)
BOSS_X = 25.5
BOSS_Z_LOW = 6.2
BOSS_Z_HIGH = 37.8
BOSS_OD = 5.4
BOSS_SCREW_TAP_D = 1.8        # M2 self-tapping pilot in front shell
BOSS_SCREW_CLR_D = 2.3        # M2 clearance hole in back cover
BOSS_CBORE_D = 4.4            # M2 head counterbore in back cover
BOSS_CBORE_DEPTH = 1.8

# Interlocking perimeter lip (on Back Cover stepping inside Front Shell)
LIP_DEPTH = 1.6
LIP_THICK = 1.0
LIP_CLR = 0.2                 # 0.2 mm FDM print clearance

# Keychain lug on top center (X-axis tunnel so keyring lies flat in XZ plane like the poster!)
LUG_W = 7.2                   # Width along X (tunnel length)
LUG_H = 8.4                   # Protrudes above Z = 44.0 to Z = 52.4
LUG_D = 8.0                   # Depth along Y (centered at Y = -2.0, strictly on Front Shell)
LUG_Y_CENTER = -2.0
LUG_HOLE_R = 2.5
LUG_HOLE_Z = CASE_H + 3.8     # Z = 47.8 (hole bottom at Z = 45.3, top at Z = 50.3)

# Keyring split ring (torus lying in XZ plane, bottom wire rests cleanly on hole floor Z = 45.3)
RING_MINOR_R = 1.35
RING_MAJOR_R = 9.0
RING_CENTER_Z = (LUG_HOLE_Z - LUG_HOLE_R) + RING_MAJOR_R + RING_MINOR_R  # 55.65 -> tangent at Z = 45.3

# Touch sensor TTP223 (top-right beside keychain lug, behind thinned 1.2 mm roof)
TTP_W = 15.0
TTP_D = 11.0
TTP_T = 1.6
TTP_X_CENTER = 13.0           # X in [+5.5, +20.5], cleanly beside keychain lug (+3.6) & clear of right boss (+22.8)
TTP_Y_CENTER = -3.3           # Y in [-8.8, +2.2], flush with front inner wall & clear of Back Cover lip at +2.6
TOUCH_ROOF_T = 1.3            # Thinned from 2.2 mm down to 1.3 mm (1.0 mm under tactile groove) for crisp touch sensitivity

# Slide switch ON/OFF (left wall, Front Shell)
SW_Z_CENTER = 22.0
SW_Y_CENTER = -3.0
SW_SLOT_H = 8.4
SW_SLOT_D = 3.2
SW_BODY_X = 4.2
SW_BODY_Y = 4.2
SW_BODY_Z = 8.6

# TP4056 USB-C Charger (right side, Back Cover)
TP_W = 26.0
TP_H = 17.2
TP_T = 1.6
TP_Z_CENTER = 22.0
TP_Y_PCB_FRONT = 4.4          # PCB Y in [4.4, 6.0], USB-C extends toward +Y into Y = [6.0, 8.8]
USBC_W = 9.6
USBC_H = 4.0                  # Pill-shaped cutout height (along Y)

# Li-Po 3.7V 300mAh Battery (left-center, Back Cover)
BAT_W = 30.0
BAT_H = 25.0
BAT_T = 4.8
BAT_X_CENTER = -13.5          # X in [-28.5, +1.5]
BAT_Z_CENTER = 22.0           # Z in [9.5, 34.5]
BAT_Y_FRONT = 4.0             # Y in [4.0, 8.8] (rests right against Back Cover inner wall at +8.8)

# ESP32-C3 SuperMini (middle layer behind OLED, bottom service USB-C)
ESP_W = 18.0
ESP_H = 22.5
ESP_T = 1.6
ESP_X_CENTER = 11.5           # X in [+2.5, +20.5] (clear of right bosses at X=+25.5)
ESP_Z_BOTTOM = 2.2            # Z in [2.2, 24.7] (seated directly on inner bottom wall Z = 2.2)
ESP_Y_PCB = -3.6              # PCB Y in [-3.6, -2.0], components/USB-C Y in [-2.0, +1.4]

# Output directory (portabel: otomatis menyimpan ke folder tempat script ini berada)
OUT_DIR = os.path.dirname(os.path.abspath(__file__))
os.makedirs(OUT_DIR, exist_ok=True)


def rounded_rect_extrude(width: float, height: float, radius: float,
                         y_start: float, y_end: float, z_center: float = CASE_H / 2.0,
                         x_center: float = 0.0) -> Solid:
    """Create a rounded rectangle solid extruded along +Y from y_start to y_end."""
    length = y_end - y_start
    with BuildPart() as p:
        with BuildSketch(Plane.XZ.offset(-y_start)) as s:
            with Locations((x_center, z_center)):
                RectangleRounded(width, height, radius)
        extrude(amount=-length)  # Plane.XZ normal points toward -Y, so -length goes +Y
    return p.part


def make_front_shell() -> Solid:
    """Build the Orange Front Shell (Y = -11.0 to +3.0) with bezel, lug, cutouts, bosses, and ribs."""
    # 1. Outer body (Y = -11.0 to +3.0)
    shell = rounded_rect_extrude(CASE_W, CASE_H, CORNER_R, Y_FRONT, Y_SPLIT)

    # Soft rounded bevel on the front perimeter edge (at Y = Y_FRONT)
    front_edges = shell.edges().filter_by(lambda e: abs(e.center().Y - Y_FRONT) < 0.05)
    shell = fillet(front_edges, radius=EDGE_FILLET)

    # 2. Integrated top keychain lug (X-axis tunnel so metallic ring faces forward like poster!)
    with BuildPart() as lug_bp:
        with BuildSketch(Plane.YZ) as s:
            with Locations((LUG_Y_CENTER, CASE_H + LUG_H / 2.0 - 1.5)):
                RectangleRounded(LUG_D, LUG_H + 3.0, 3.6)
        extrude(amount=LUG_W / 2.0, both=True)
    lug = lug_bp.part

    # Cut X-axis keychain ring tunnel through the lug
    with BuildPart() as hole_bp:
        with BuildSketch(Plane.YZ.offset(-LUG_W)):
            with Locations((LUG_Y_CENTER, LUG_HOLE_Z)):
                Circle(LUG_HOLE_R)
        extrude(amount=LUG_W * 2.0)
    lug = lug - hole_bp.part
    shell = shell + lug

    # 3. Hollow internal cavity (from Y = -8.8 to +3.0)
    cavity = rounded_rect_extrude(INNER_W, INNER_H, INNER_R, Y_FRONT + WALL_FB, Y_SPLIT + 1.0)
    shell = shell - cavity

    # 4. Stepped interlocking groove along the mating rim (Y = +1.4 to +3.0)
    groove_w = INNER_W + 2.0 * (LIP_THICK + LIP_CLR)
    groove_h = INNER_H + 2.0 * (LIP_THICK + LIP_CLR)
    groove_r = INNER_R + LIP_THICK + LIP_CLR
    groove = rounded_rect_extrude(groove_w, groove_h, groove_r, Y_SPLIT - LIP_DEPTH, Y_SPLIT + 0.5)
    shell = shell - groove

    # 5. Front poster-style recessed screen bezel pocket (Y = -11.0 to -9.6)
    bezel_pocket = rounded_rect_extrude(BEZEL_W, BEZEL_H, BEZEL_R, Y_FRONT - 0.5, Y_FRONT + BEZEL_DEPTH)
    shell = shell - bezel_pocket

    # 6. OLED active display window cut completely through front wall (Y = -11.0 to -8.0)
    oled_window = rounded_rect_extrude(OLED_WIN_W, OLED_WIN_H, 1.8, Y_FRONT - 0.5, Y_FRONT + WALL_FB + 1.0,
                                       z_center=OLED_Z_CENTER)
    shell = shell - oled_window

    # 7. Top-right thinned capacitive touch pocket inside roof for TTP223 (beside keychain lug!)
    # Keep Y strictly <= +2.3 so it never intersects Back Cover lip at Y = +2.6
    with BuildPart() as ttp_pocket_bp:
        with Locations((TTP_X_CENTER, TTP_Y_CENTER, CASE_H - TOUCH_ROOF_T - 1.5)):
            Box(TTP_W + 1.0, TTP_D + 0.2, 3.0)
    shell = shell - ttp_pocket_bp.part

    # Sleek tactile touch-zone outline groove on top-right exterior face (0.3 mm deep, guides petting/tapping!)
    with BuildPart() as groove_outer_bp:
        with BuildSketch(Plane.XY.offset(CASE_H - 0.3)):
            with Locations((TTP_X_CENTER, TTP_Y_CENTER)):
                RectangleRounded(13.6, 8.6, 2.6)
        extrude(amount=0.8)
    with BuildPart() as groove_inner_bp:
        with BuildSketch(Plane.XY.offset(CASE_H - 0.35)):
            with Locations((TTP_X_CENTER, TTP_Y_CENTER)):
                RectangleRounded(12.2, 7.2, 2.0)
        extrude(amount=0.9)
    touch_groove = groove_outer_bp.part - groove_inner_bp.part
    shell = shell - touch_groove

    # Subtle center tactile dot inside the touch zone (0.3 mm dimple so finger feels exact tap spot!)
    with BuildPart() as dot_bp:
        with BuildSketch(Plane.XY.offset(CASE_H - 0.3)):
            with Locations((TTP_X_CENTER, TTP_Y_CENTER)):
                Circle(1.3)
        extrude(amount=0.8)
    shell = shell - dot_bp.part

    # 8. Left side recessed Slide Switch ON/OFF slot + thumb relief
    with BuildPart() as sw_cut_bp:
        # Through-slot for switch actuator
        with Locations((-CASE_W / 2.0 + WALL_SIDE / 2.0, SW_Y_CENTER, SW_Z_CENTER)):
            Box(WALL_SIDE + 2.0, SW_SLOT_D, SW_SLOT_H)
        # Outer finger relief recess (0.9 mm deep)
        with Locations((-CASE_W / 2.0 + 0.45, SW_Y_CENTER, SW_Z_CENTER)):
            Box(1.2, 6.2, 12.0)
    shell = shell - sw_cut_bp.part

    # 9. Bottom service USB-C slot for ESP32-C3 firmware upload (centered at X = ESP_X_CENTER, Y = -0.6)
    with BuildPart() as esp_usb_bp:
        with BuildSketch(Plane.XY.offset(-0.5)):
            with Locations((ESP_X_CENTER, -0.6)):
                SlotOverall(USBC_W, USBC_H)
        extrude(amount=WALL_SIDE + 1.5)
    shell = shell - esp_usb_bp.part

    # 10. Right-side notch for TP4056 USB-C connector clearance if it spans split plane
    # (TP4056 sits cleanly in Back Cover Y = +4.4..+8.8, well behind Y_SPLIT = +3.0, so Front Shell stays solid!)

    # 11. Internal 4x M2 Corner Screw Bosses (anchored to Front Shell inner wall at Y = -8.8 up to Y = +3.0)
    boss_len = Y_SPLIT - (Y_FRONT + WALL_FB)  # 11.8 mm
    for bx in (-BOSS_X, BOSS_X):
        for bz in (BOSS_Z_LOW, BOSS_Z_HIGH):
            with BuildPart() as boss_bp:
                with BuildSketch(Plane.XZ.offset(-(Y_FRONT + WALL_FB))):
                    with Locations((bx, bz)):
                        Circle(BOSS_OD / 2.0)
                extrude(amount=-boss_len)
            with BuildPart() as tap_bp:
                with BuildSketch(Plane.XZ.offset(-(Y_SPLIT - 7.0))):
                    with Locations((bx, bz)):
                        Circle(BOSS_SCREW_TAP_D / 2.0)
                extrude(amount=-7.5)
            shell = shell + boss_bp.part - tap_bp.part

    # 12. Internal OLED 0.96" mounting standoffs (4 posts from Y = -8.8 to Y = -5.6, seating OLED PCB)
    oled_standoff_len = 3.2  # reaches Y = -5.6
    for ox in (-11.2, 11.2):
        for oz in (OLED_Z_CENTER - 11.2, OLED_Z_CENTER + 11.2):
            with BuildPart() as post_bp:
                with BuildSketch(Plane.XZ.offset(-(Y_FRONT + WALL_FB))):
                    with Locations((ox, oz)):
                        Circle(1.5)
                extrude(amount=-oled_standoff_len)
            shell = shell + post_bp.part

    # 13. Internal ESP32-C3 side guide rails (seated on inner bottom wall Z = 2.2, clear of OLED at Y = -4.0)
    for rx in (ESP_X_CENTER - ESP_W / 2.0 - 0.8, ESP_X_CENTER + ESP_W / 2.0 + 0.8):
        with BuildPart() as rail_bp:
            with Locations((rx, -1.05, 13.0)):
                Box(1.4, 5.3, 21.6)
        shell = shell + rail_bp.part

    # 14. Internal Slide Switch retention shelf (left wall inside Front Shell)
    for dz in (-5.2, 5.2):
        with BuildPart() as sw_rib_bp:
            with Locations((-CASE_W / 2.0 + WALL_SIDE + 2.2, SW_Y_CENTER, SW_Z_CENTER + dz)):
                Box(4.6, 4.6, 1.4)
        shell = shell + sw_rib_bp.part

    # 15. Internal TTP223 retention ledges (left/right of TTP223 on top-right roof, strictly Y <= +2.2)
    for dx in (-TTP_W / 2.0 - 1.1, TTP_W / 2.0 + 1.1):
        with BuildPart() as ttp_rib_bp:
            with Locations((TTP_X_CENTER + dx, TTP_Y_CENTER, CASE_H - TOUCH_ROOF_T - 1.6)):
                Box(1.4, TTP_D, 3.2)
        shell = shell + ttp_rib_bp.part

    shell.label = "Mimo_Front_Shell"
    shell.color = Color("#FF8A18")  # Vibrant Poster Warm Orange
    return shell


def make_back_cover() -> Solid:
    """Build the Orange Back Cover (Y = +3.0 to +11.0) with lip, battery cradle, TP4056 USB-C cutout, & M2 counterbores."""
    # 1. Outer body (Y = +3.0 to +11.0)
    back = rounded_rect_extrude(CASE_W, CASE_H, CORNER_R, Y_SPLIT, Y_BACK)

    # Soft rounded bevel on the back perimeter edge (at Y = Y_BACK)
    back_edges = back.edges().filter_by(lambda e: abs(e.center().Y - Y_BACK) < 0.05)
    back = fillet(back_edges, radius=EDGE_FILLET)

    # 2. Interlocking perimeter tongue stepping forward from Y = +3.0 to Y = +1.6
    lip_outer = rounded_rect_extrude(
        INNER_W + 2.0 * LIP_THICK,
        INNER_H + 2.0 * LIP_THICK,
        INNER_R + LIP_THICK,
        Y_SPLIT - (LIP_DEPTH - 0.2),
        Y_SPLIT + 0.5,
    )
    lip_inner = rounded_rect_extrude(
        INNER_W,
        INNER_H,
        INNER_R,
        Y_SPLIT - LIP_DEPTH - 0.5,
        Y_SPLIT + 0.5,
    )
    lip = lip_outer - lip_inner
    back = back + lip

    # 3. Hollow internal back cavity (from Y = +3.0 to +8.8)
    back_cavity = rounded_rect_extrude(INNER_W, INNER_H, INNER_R, Y_SPLIT - 2.0, Y_BACK - WALL_FB)
    back = back - back_cavity

    # 4. Internal 4x M2 Corner Bosses with clearance hole + counterbore from the outside back face
    boss_len = (Y_BACK - WALL_FB) - Y_SPLIT  # 5.8 mm
    for bx in (-BOSS_X, BOSS_X):
        for bz in (BOSS_Z_LOW, BOSS_Z_HIGH):
            with BuildPart() as b_boss:
                with BuildSketch(Plane.XZ.offset(-Y_SPLIT)):
                    with Locations((bx, bz)):
                        Circle(BOSS_OD / 2.0)
                extrude(amount=-boss_len)
            back = back + b_boss.part

    # Cut M2 clearance & counterbore through each corner
    for bx in (-BOSS_X, BOSS_X):
        for bz in (BOSS_Z_LOW, BOSS_Z_HIGH):
            with BuildPart() as clr_bp:
                with BuildSketch(Plane.XZ.offset(-(Y_SPLIT - 1.0))):
                    with Locations((bx, bz)):
                        Circle(BOSS_SCREW_CLR_D / 2.0)
                extrude(amount=-(CASE_D))
            with BuildPart() as cb_bp:
                with BuildSketch(Plane.XZ.offset(-(Y_BACK - BOSS_CBORE_DEPTH))):
                    with Locations((bx, bz)):
                        Circle(BOSS_CBORE_D / 2.0)
                extrude(amount=-(BOSS_CBORE_DEPTH + 1.0))
            back = back - clr_bp.part - cb_bp.part

    # 5. Right-side TP4056 USB-C Charging Port cutout (pill slot centered at Z = 22.0, Y = +7.2)
    # On Plane.YZ, local X = world Y, local Y = world Z -> 4.0 mm in Y, 9.8 mm in Z
    with BuildPart() as tp_usb_bp:
        with BuildSketch(Plane.YZ.offset(CASE_W / 2.0 - WALL_SIDE - 1.0)):
            with Locations((7.2, TP_Z_CENTER)):
                RectangleRounded(4.0, 9.8, 1.8)
        extrude(amount=WALL_SIDE + 2.5)
    back = back - tp_usb_bp.part

    # Tiny charging status LED peephole (Ø 1.8 mm) right above USB-C port on the right wall
    with BuildPart() as led_hole_bp:
        with BuildSketch(Plane.YZ.offset(CASE_W / 2.0 - WALL_SIDE - 1.0)):
            with Locations((7.2, TP_Z_CENTER + 7.2)):
                Circle(0.9)
        extrude(amount=WALL_SIDE + 2.5)
    back = back - led_hole_bp.part

    # 6. Internal Battery-to-TP4056 protective divider rib (prevents anything poking Li-Po pouch)
    with BuildPart() as bat_div_bp:
        with Locations((2.2, 6.6, BAT_Z_CENTER)):
            Box(1.4, 4.4, 25.0)
    back = back + bat_div_bp.part

    # Top & bottom Battery cradle retention ribs
    for dz in (-BAT_H / 2.0 - 0.9, BAT_H / 2.0 + 0.9):
        with BuildPart() as bat_rib_bp:
            with Locations((BAT_X_CENTER, 7.0, BAT_Z_CENTER + dz)):
                Box(26.0, 3.6, 1.4)
        back = back + bat_rib_bp.part

    # TP4056 support ledges on Back Cover
    for dz in (-TP_H / 2.0 - 0.9, TP_H / 2.0 + 0.9):
        with BuildPart() as tp_rib_bp:
            with Locations((16.5, 7.0, TP_Z_CENTER + dz)):
                Box(20.0, 3.6, 1.4)
        back = back + tp_rib_bp.part

    back.label = "Mimo_Back_Cover"
    back.color = Color("#E87410")  # Slightly deeper warm orange to highlight split seam
    return back


def make_front_lens_and_face() -> list:
    """Build the recessed dark acrylic screen plate + iconic glowing cyan robot eyes & smile from the poster."""
    parts = []

    # 1. Dark glossy screen bezel plate seated flush inside the front bezel pocket (Y = -10.3 to -9.6)
    y_lens_front = Y_FRONT + BEZEL_DEPTH - 0.7   # -10.3 (recessed 0.7 mm inside poster orange rim!)
    y_lens_back = Y_FRONT + BEZEL_DEPTH          # -9.6  (seats flush on bezel floor)
    lens = rounded_rect_extrude(LENS_W, LENS_H, LENS_R, y_lens_front, y_lens_back)
    lens.label = "Front_Dark_Screen_Plate"
    lens.color = Color(0.08, 0.10, 0.14)
    parts.append(lens)

    # 2. Cute glowing cyan happy eyes & smile (pixel-art arch eyes + smile matching poster!)
    # Seated cleanly on front face of the dark screen plate (Y = -10.6 to -10.3)
    y_face_front = y_lens_front - 0.3
    y_face_back = y_lens_front
    eye_blocks = []

    # Left happy eye (arch made of crisp pixel blocks)
    # Center around X = -9.0, Z = 24.5
    left_eye_coords = [
        (-13.0, 22.8, 2.2, 2.8),
        (-11.2, 24.8, 2.4, 2.4),
        (-9.0,  25.8, 3.0, 2.2),
        (-6.8,  24.8, 2.4, 2.4),
        (-5.0,  22.8, 2.2, 2.8),
    ]
    # Right happy eye (mirror at X = +9.0, Z = 24.5)
    right_eye_coords = [(-x, z, w, h) for (x, z, w, h) in left_eye_coords]
    # Cute pixel smile below center (Z = 17.5)
    smile_coords = [
        (0.0, 18.2, 7.6, 2.0),
        (0.0, 16.4, 4.4, 1.8),
    ]

    with BuildPart() as eyes_bp:
        for (cx, cz, bw, bh) in (left_eye_coords + right_eye_coords + smile_coords):
            with BuildSketch(Plane.XZ.offset(-y_face_front)):
                with Locations((cx, cz)):
                    RectangleRounded(bw, bh, 0.4)
            extrude(amount=-(y_face_back - y_face_front))
    eyes = eyes_bp.part
    eyes.label = "Mimo_Cyan_Robot_Eyes"
    eyes.color = Color(0.26, 0.86, 0.99)  # Poster Cyan Glow
    parts.append(eyes)

    return parts


def make_keyring_and_switch() -> list:
    """Build the brushed silver metallic keyring and the physical slide switch actuator."""
    parts = []

    # 1. Metallic split keyring (torus lying in XZ plane, passing through the top lug hole)
    with BuildPart() as ring_bp:
        with Locations(Pos(0.0, LUG_Y_CENTER, RING_CENTER_Z) * Rot(90, 0, 0)):
            Torus(major_radius=RING_MAJOR_R, minor_radius=RING_MINOR_R)
    ring = ring_bp.part
    ring.label = "Keychain_Split_Ring"
    ring.color = Color(0.76, 0.80, 0.85)
    parts.append(ring)

    # 2. Slide switch body + external charcoal knob (in ON position toward upper end)
    with BuildPart() as sw_bp:
        # Internal switch housing seated against inner left wall (X = -29.8 .. -25.6)
        with Locations((-CASE_W / 2.0 + WALL_SIDE + SW_BODY_X / 2.0, SW_Y_CENTER, SW_Z_CENTER)):
            Box(SW_BODY_X, SW_BODY_Y, SW_BODY_Z)
        # External slider actuator knob protruding 0.6 mm past left wall (easy thumb slide)
        with Locations((-CASE_W / 2.0 + 1.1, SW_Y_CENTER, SW_Z_CENTER + 1.6)):
            Box(3.4, 2.4, 3.0)
    sw = sw_bp.part
    sw.label = "Slide_Switch_ON_OFF"
    sw.color = Color(0.18, 0.20, 0.24)
    parts.append(sw)

    return parts


def make_internal_electronics() -> list:
    """Model the real internal electronics modules accurately for cross-section & clearance verification."""
    parts = []

    # 1. OLED 0.96" Module (Glass + Blue PCB seated cleanly on the 4 front standoffs at Y = -5.6)
    with BuildPart() as oled_bp:
        # Glass panel bonded on front of PCB (Y = -7.0 to -5.6)
        with Locations((0.0, -6.3, OLED_Z_CENTER)):
            Box(OLED_GLASS_W, OLED_GLASS_T, OLED_GLASS_H)
        # PCB seated on standoffs (Y = -5.6 to -4.0)
        with Locations((0.0, -4.8, OLED_Z_CENTER)):
            Box(OLED_PCB_W, OLED_PCB_T, OLED_PCB_H)
    oled = oled_bp.part
    oled.label = "OLED_096_SSD1306"
    oled.color = Color(0.10, 0.28, 0.56)
    parts.append(oled)

    # 2. ESP32-C3 SuperMini (seated between internal guide rails at Z = 2.4..24.9, Y = -3.6..+1.0)
    with BuildPart() as esp_bp:
        # Black PCB (Y = -3.6 to -2.0)
        with Locations((ESP_X_CENTER, -2.8, ESP_Z_BOTTOM + ESP_H / 2.0)):
            Box(ESP_W, ESP_T, ESP_H)
        # USB-C port on bottom of ESP32-C3 aligned with bottom service slot
        with Locations((ESP_X_CENTER, -0.4, ESP_Z_BOTTOM + 3.2)):
            Box(8.8, 3.2, 6.4)
        # ESP32-C3 QFN chip
        with Locations((ESP_X_CENTER, -1.55, ESP_Z_BOTTOM + 13.5)):
            Box(5.5, 0.9, 5.5)
    esp = esp_bp.part
    esp.label = "ESP32_C3_SuperMini"
    esp.color = Color(0.12, 0.13, 0.16)
    parts.append(esp)

    # 3. Li-Po 3.7V 300mAh Battery Pouch (seated flush against Back Cover inner wall at Y = +8.8)
    with BuildPart() as bat_bp:
        with Locations((BAT_X_CENTER, Y_BACK - WALL_FB - BAT_T / 2.0, BAT_Z_CENTER)):
            Box(BAT_W, BAT_T, BAT_H)
    bat = bat_bp.part
    bat.label = "LiPo_3V7_300mAh_Battery"
    bat.color = Color(0.75, 0.77, 0.80)
    parts.append(bat)

    # 4. TP4056 USB-C Charger Module (seated against Back Cover inner wall, USB-C aligned to right slot)
    with BuildPart() as tp_bp:
        # Blue PCB (Y = +4.4 to +6.0)
        with Locations((16.0, 5.2, TP_Z_CENTER)):
            Box(TP_W, TP_T, TP_H)
        # USB-C receptacle reaching right wall cutout (X = +22.5 .. +29.8, Y = +6.0 .. +8.8)
        with Locations((26.2, 7.2, TP_Z_CENTER)):
            Box(7.2, 3.2, 8.8)
    tp = tp_bp.part
    tp.label = "TP4056_USBC_Charger"
    tp.color = Color(0.08, 0.36, 0.72)
    parts.append(tp)

    # 5. TTP223 Red Touch Sensor Module (mounted flush against thinned top-right roof beside keychain lug)
    with BuildPart() as ttp_bp:
        with Locations((TTP_X_CENTER, TTP_Y_CENTER, CASE_H - TOUCH_ROOF_T - TTP_T / 2.0)):
            Box(TTP_W, TTP_D, TTP_T)
    ttp = ttp_bp.part
    ttp.label = "TTP223_Touch_Sensor"
    ttp.color = Color(0.78, 0.14, 0.14)
    parts.append(ttp)

    return parts


# =====================================================================
# 2. BUILD & EXPORT PRINTABLE PARTS + FULL SHOWCASE ASSEMBLY
# =====================================================================
front_shell = make_front_shell()
back_cover = make_back_cover()
lens_and_face = make_front_lens_and_face()
hardware_ext = make_keyring_and_switch()
internals = make_internal_electronics()

# Export individual 3D-printable shell parts (ready for Cura / Bambu Studio / PrusaSlicer)
export_stl(front_shell, os.path.join(OUT_DIR, "mimo_front_shell.stl"))
export_step(front_shell, os.path.join(OUT_DIR, "mimo_front_shell.step"))
export_stl(back_cover, os.path.join(OUT_DIR, "mimo_back_cover.stl"))
export_step(back_cover, os.path.join(OUT_DIR, "mimo_back_cover.step"))

# Assemble full showcase model (multi-color XCAF STEP + STL)
all_parts = [front_shell, back_cover] + lens_and_face + hardware_ext + internals
result = Compound(children=all_parts, label="Mimo_Smart_Keychain_Showcase")
