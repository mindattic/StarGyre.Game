"""Cuts the game's sound effects and the air of its places out of recorded libraries (RSG-T356).

    python -P tools/sounds.py R:/Assets/Sonniss Assets/ThirdParty/Sounds/Resources/Sounds [slot ...]

The recordings are Sonniss' GDC game audio bundles: free for use in a game, but not to be handed on as sounds, so what this writes goes to the
ignored Assets/ThirdParty and never into the repo. Where it is missing the game makes its own sounds, as it always did.

EFFECTS: a slot is an Sfx, l m or h for calls pitched low, as it is, or high, and then its recordings: part of the file's name, where in it to
start, how long to go on. All of a slot are brought to one loudness (dB). AIR is what each kind of place sounds like, made to loop.
"""
import os, subprocess, sys
import numpy as np

RATE = 44100
EFFECTS = {
    'Shot-m': (-19, [('Energy Gun - shot_single_2', .12, .42), ('Weapon Shot Blaster-06', 0, .4)]),
    'Shot-l': (-17, [('LaserBlast_Medium_027', .02, .55), ('blaster_laser_boom_zap_08', .2, .8)]),
    'Hit-m': (-21, [('Bullet Impact 22', 0, .45), ('Hit Impact Metal Scrap Debris_UC 06', 0, .26), ('Impact - Tech Debris 12', .05, .6)]),
    'Hit-l': (-19, [('steel bulkhead hit, low 01', .08, .8), ('Grenade Launcher 2 - Hit 2', 0, .8), ('Crossbow -Arrow Hit 2', .22, .55)]),
    'Hit-h': (-22, [('bullet_impact_ice_06', .04, .28), ('Ice_impact_lite_02', 0, .35), ('rock impact medium 26', .08, .3)]),
    'Ping-m': (-23, [('Signum_source_synth_impact_high-pitched_5', .2, .7), ('Drop Fall Metal Rattle Scrap Debris_UC 10', .12, .6)]),
    'Ping-l': (-22, [('Hit Impact Hard Metal Scrap Debris_UC 01', .2, .8), ('dry hard metal impact with rust debris 20', .08, .9)]),
    'Ping-h': (-24, [('Window,Small,Crack,Medium Impact,Bright', 0, .4), ('Glass,Shards,Smash,Medium Impact', 0, .5)]),
    'Boom-m': (-15, [('Explosion Sci-Fi Plasma-04', 0, 1.6), ('explosion_large_07', .03, 1.3), ('EFX EXT Mortar Explosion 08', .22, 1.3)]),
    'Boom-l': (-14, [('Heavy Magical Explosion_SI 03', .15, 2.), ('Explosion 8', .02, 2.4), ('explosion_underwater_blast_04', .03, 1.8)]),
    'Boom-h': (-17, [('boulder_impact_on_stones_14', 0, .7), ('Marble_Impacts_06', 0, .9), ('Hit Rock Debris_RBD 02', .08, .9)]),
    'BigBoom-m': (-12, [('Impact_Boom_Distorted_02', 0, 3.2), ('DP-Cinematic impact_Sci-fi-03', 0, 3.2), ('explosion-whooshe-020', 2.7, 4.)]),
    'BigBoom-l': (-11, [('Explosion Warped', .1, 4.5), ('Thunder_Boom_Fienup_005', 6.6, 4.5), ('Space Explosions_01', 2.4, 3.8)]),
    'BigBoom-h': (-13, [('dry rusty metal impact with collapse 08', .08, 2.6), ('explosion-whooshe-003', 3.1, 2.6), ('Heavy Sci-Fi Hit_HW 09', .95, 2.6)]),
    'PlayerDie-m': (-10, [('beep-mine-explosion-002', .6, 3.2)]),
    'Roll-m': (-19, [('Action Swirl Whoosh_HW 04', .05, .95), ('torch_whoosh_20', .05, 1.)]),
    'Roll-l': (-18, [('morph_whoosh_13', .4, 1.6), ('Whoosh Transition Doppler FX 002', .1, 1.8)]),
    'Roll-h': (-20, [('Fast Action Swish_HW 05', .5, .5), ('Action Swish_HW 02', .1, .6)]),
    'WallPass-m': (-18, [('metal_whoosh_021', .3, 2.2), ('Whoosh Transition Doppler FX 017', .5, 2.2)]),
    'WallPass-l': (-17, [('WHOOSH_15_space_vehicle', .5, 2.6), ('metal_whoosh_037', .8, 2.4)]),
    'WallPass-h': (-19, [('MatiasMacSD - SURREAL/Whoosh_003', 2.3, 1.6), ('Long Rising Whoosh', 0, 1.1)]),
    'Flick-m': (-25, [('User Interface Click Button 25', 0, .25), ('ExoInterface - Cursor Click 25', .13, .35)]),
    'Flick-l': (-23, [('InterfaceButtonDigital-06', 0, .4), ('Spaceship Interface 10', .05, .5)]),
    'Flick-h': (-26, [('glitch light 04', .55, .16), ('ExoInterface - Cursor Click 25', .13, .3)]),
    'PowerUp-m': (-19, [('sci-fi_device_item_power_up_flash_01', 0, 1.2)]),
    'PowerUp-l': (-20, [('Articulations - Reverses - Energy 01', 1.3, 2.), ('casting_charge_matter_grow_04', 0, 1.2)]),
    'PowerUp-h': (-20, [('retro_powerup_collect_11', 0, .9)]),
    'Warning-m': (-20, [('CSFX-2_Alarms_09', 0, 1.95), ('Mine or System activation-13', 0, 2.4)]),
    'Warning-l': (-19, [('SPACESHIP-INTERIORS-ALARM-7', .02, 2.1), ('alarm_loops_08', 0, 1.7)]),
    'ExtraLife-m': (-18, [('Action Confirm - Long 05', .12, 2.4)]),
    'Select-m': (-23, [('UI_SoundPack11_Select_v14', .48, .7)]),
    'MenuMove-m': (-27, [('UI_SoundPack11_Scroll_v09', .48, .4)]),
    'Back-m': (-24, [('UI_SoundPack11_Back_v1', .58, .7)]),
    'Pause-m': (-22, [('Window Close - Short 16', .12, 1.3)]),
    'Coin-m': (-21, [('UI,Alert,Clean,Metallic,Double,Fast', 0, .8)]),
    'GameOver-m': (-18, [('dark-ui power on off dark 02', 10.4, 2.8)]),
    'Victory-m': (-17, [('Signum_Value_xzvz', 0, 5.)]),
    # What the materials of the places do, by themselves.
    'Ice-m': (-17, [('Iceberg,Designed,Impact,Crack,Shatter,Huge_08', 2.1, 3.), ('Ice,Impact,Large,Slide_18', .5, 1.6), ('Ice,Impact,Medium,Slide_04', .22, 1.4)]),
    'Glass-m': (-19, [('Glass_Break_Pane_702T_Fienup_005', 0, 1.9), ('SH101_Glass_Break_Pane_702T_Fienup_004', 0, 1.7)]),
    'Rock-m': (-15, [('Collapsed Stone House - Rock Single Large', 5.2, 1.7), ('Collapsed Stone House - Rock Single Large', 2.5, 1.8), ('Hit Rock Debris_RBD 02', .08, 1.3)]),
    'Metal-m': (-15, [('dry rusty metal impact with collapse 08', .08, 2.2), ('dry hard metal impact with rust debris 20', .08, 2.4), ('Crush Rattle Metal Scrap Debris_UC 04', .8, 1.6)]),
    'Zap-m': (-20, [('High Voltage Electric Arcs 2', .5, .8), ('Arc Weld Electrical Sparks 3', .5, .7), ('Damp Electric Shock 8', 0, .8)]),
    'Steam-m': (-20, [('Steam Blast,Tube or Pipe,Distant', .9, 2.2), ('Steam release hot with medium pressure', 16.5, 2.4)]),
    'Fire-m': (-18, [('Designed Fire - Impacts - Large, ignition 03', 0, 2.2), ('Steampunk Weapons - Firestorm Flamer - set_1', .5, 2.)]),
    'Splash-m': (-18, [('Splash_Dive_Fienup_002', 0, 2.), ('Sci-fi,Water,Hit,Punch,Impact', 0, 1.6)]),
    'Thunder-m': (-14, [('thunder_strike_03', 0, 6.), ('thunder_clap_04', 0, 6.), ('Thunder_Crack_Fienup_016', 0, 6.)]),
}
# Kind of place (PropsKind) -> recordings laid over each other: name, start, level in dB under the bed's own.
AIR = {
    'Space': [('Deep Space Rumble_01', 2, 0), ('SPACESHIP-INTERIORS-LOW-10', 5, -6)],
    'Wreck': [('Deep Space Rumble_01', 14, 0), ('drone_clattering_machine', 4, -5)],
    'Works': [('Factory drone,Conveyor belt', 4, 0), ('BM Heavy Machinery 18', 1, -4)],
    'Clock': [('BM Ambient Machinery 21', 1, 0), ('Industrial drone,Metal,Clinking', 2, -4)],
    'Fire': [('Lava Lava Short Windy Crackles', 2, 0), ('Burning_House_t4_Fire_low', 4, -8)],
    'Under': [('Hvac,Ventilation,Exhaust', 2, 0), ('Garage, Light, Steady, Heavy Drips', 3, -4)],
    'Lab': [('Alien Spacecraft Electrical Drone 09', 4, 0), ('Hvac,Cooling unit', 2, -5)],
    'Cave': [('Drone Airy Cavern', 4, 0), ('cave_drips_05_30_loop', 0, -3)],
    'Ice': [('wind_harsh_mountain_02_30_loop', 0, 0), ('Drone Space Rain', 5, -9)],
    'Desert': [('wind_desert_01_60_loop', 0, 0)],
    'Storm': [('Wind_Heavy_Fienup_001', 1, 0), ('Thunderstorm_Distant', 4, -2)],
    'Sea': [('Many waves crashing 2', 3, 0), ('wind_blustery_08_loop', 0, -8)],
    'Deep': [('STFX Underwater Liquid very slow', 1, -4), ('Dive in cave MS', 6, 0)],
    'Jungle': [('BG_Swaziland_Mkhaya_Jungle_2pm', 6, 0), ('jungle_hawaiian_morning', 5, -4)],
    'City': [('City Day Far Highway Rumble', 3, 0), ('RAIN_Exterior, Rooftop, Medium', 4, -4)],
    'Crypt': [('Underground atmosphere - Wind 2', 0, 0), ('gates_ofmydian', 3, -5)],
    'Dream': [('Alien Soundscape_02', 10, 0), ('Drone Rising Skys', 6, -4)],
    'Gut': [('STFX Underwater Liquid very slow', 1, 0), ('Drone_DungeonRumble_01', 3, 0)],
    'Drive': [('SPACESHIP-INTERIORS-LOW-53', 2, 0), ('force_field_5_loop', 0, -8)],       # the ship's own, not a place's
    'Dread': [('amb_JD_drone_pulsing_darkness', 4, 0), ('Drone_SciFi_TonalRumble_01', 2, -3)],
}
AIRS, SECONDS, FADE = -27, 28, 4.


def find(lib, name, seen={}):
    if not seen:
        for at, _, files in os.walk(lib):
            for f in files:
                if f.lower().endswith(('.wav', '.mp3', '.ogg', '.flac')): seen[(at + '/' + f).replace('\\', '/')] = 1
    got = sorted(p for p in seen if name.lower() in p.lower())
    if not got: print('  MISSING', name); return None
    return got[0]


def take(path, start, long):
    r = subprocess.run(['ffmpeg', '-v', 'error', '-ss', str(start), '-t', str(long), '-i', path, '-ac', '2', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True)
    return np.frombuffer(r.stdout, np.float32).reshape(-1, 2).astype(np.float64).copy()


def loudest(x, part=0.08):
    """The loudest stretch of it, in dB: what a short sound is heard as."""
    n = max(1, min(len(x), int(part * RATE)))
    e = np.cumsum(np.concatenate([[0], (x * x).mean(1)]))
    return 10 * np.log10(max(1e-12, (e[n:] - e[:-n]).max() / n))


def soft(x):
    """Peaks bent over rather than cut."""
    k = 0.8
    a = np.abs(x)
    return np.where(a > k, np.sign(x) * (k + (0.98 - k) * np.tanh((a - k) / (0.98 - k))), x)


def low_cut(x, hz):
    f = np.fft.rfft(x, axis=0); w = np.fft.rfftfreq(len(x), 1 / RATE)
    return np.fft.irfft(f * (1 / np.sqrt(1 + (hz / np.maximum(w, 1e-3)) ** 4))[:, None], len(x), axis=0)


def put(x, out, mono, q):
    if mono: x = x.mean(1, keepdims=True)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', str(x.shape[1]), '-i', '-', '-c:a', 'libvorbis', '-q:a', str(q), '-map_metadata', '-1', out], input=x.astype(np.float32).tobytes(), check=True)


def main():
    lib, out, only = sys.argv[1], sys.argv[2], sys.argv[3:]
    os.makedirs(out, exist_ok=True)
    used = set()
    for slot, (level, parts) in EFFECTS.items():
        for i, (name, start, long) in enumerate(parts):
            p = find(lib, name)
            if p is None or only and slot not in only: continue
            used.add(p)
            x = low_cut(take(p, start, long), 28)
            if len(x) < 200: print('  EMPTY', slot, name); continue
            # It begins where the sound does, and dies away.
            a = np.abs(x).max(1); first = int(np.argmax(a > a.max() * 0.03)); x = x[max(0, first - 60):]
            n = min(80, len(x)); x[:n] *= np.linspace(0, 1, n)[:, None]
            n = int(min(0.45 * len(x), 1.2 * RATE)); x[-n:] *= (np.cos(np.linspace(0, np.pi, n)) * .5 + .5)[:, None] ** 1.5
            x = soft(x * 10 ** ((level - loudest(x)) / 20))
            put(x, f'{out}/{slot}{i}.ogg', slot.split('-')[0] in ('Shot', 'Hit', 'Ping', 'Flick'), 5)
            print(f'{slot}{i} {len(x) / RATE:.2f}s peak {np.abs(x).max():.2f} {loudest(x):.1f} dB  {os.path.basename(p)[:60]}')
    for kind, parts in AIR.items():
        if only and kind not in only: continue
        mix = np.zeros((int((SECONDS + FADE) * RATE), 2)); n = 0
        for name, start, under in parts:
            p = find(lib, name)
            if p is None: continue
            used.add(p)
            x = take(p, start, SECONDS + FADE)
            while 0 < len(x) < len(mix):        # short ones go round, joined softly
                f = min(len(x) // 3, int(1.5 * RATE)); w = np.sqrt(np.linspace(0, 1, f))[:, None]
                x = np.concatenate([x[:-f], x[-f:] * w[::-1] + x[:f] * w, x[f:]])
            if len(x) == 0: print('  EMPTY', kind, name); continue
            x = low_cut(x[:len(mix)], 35)
            r = np.sqrt((x * x).mean()); x = x * 10 ** (under / 20) / max(r, 1e-9)
            mix += np.clip(x, -5, 5)            # a knock in it must not stand out every time round
        f = int(FADE * RATE); w = np.sqrt(np.linspace(0, 1, f))[:, None]
        mix[:f] = mix[:f] * w + mix[-f:] * w[::-1]; mix = mix[:-f]
        mix = soft(mix * 10 ** (AIRS / 20) / np.sqrt((mix * mix).mean()))
        put(mix, f'{out}/Air-{kind}.ogg', False, 4)
        print(f'Air-{kind} {len(mix) / RATE:.1f}s peak {np.abs(mix).max():.2f}')
    makers = sorted({os.path.basename(os.path.dirname(p)).split(' - ')[0].split(' – ')[0].strip() for p in used})
    if not only: open(f'{out}/makers.txt', 'w', encoding='utf8', newline='\n').write('\n'.join(makers) + '\n')
    print(len(used), 'recordings by', len(makers), 'makers')


main()
