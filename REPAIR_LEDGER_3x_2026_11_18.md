# 3.x Arrangement Repair Ledger: 18 November 2026 (second pass)

**Source:** 29 screenshots from `Screenshot 2026-11-18 153704.zip`, all near-side views at the Wheel Rearranger.

**Method:** each shot was re-checked using 1.5× close-ups of the front end (pilot, cylinders, leading truck) and the rear end (last driver, trailing truck, cab). Locos are named by the arrangement shown on the radio. "Long body" and "short body" only separate the two host locos where the same arrangement appears twice.

**Rule used for "inside the cab":** a wheel counts as inside the cab only if its top rises above the cab floor line. A trailing truck that sits *below* the cab floor is normal and is not counted as a fault.

**Sizes:** given relative to driver diameter, because a single side view can't give metres reliably.

**Severity:** **MAJOR** = clearly broken · **MOD** = looks wrong at a glance · **COS** = polish only.
**Confidence:** **Sure**, or **Check** (needs another angle).

## What changed from the first pass

The close-ups overturned two of the first-pass patterns:

- **Leading trucks behind the cylinders** is real on only **2** arrangements, not 11. On the long-body 4-x-x locos (Northern, Mastodon, 4-10-2, 4-12-2, 4-14-4, 4-8-2, 4-4-4-4, 4-6-6-4), the second lead axle *is* visible, and it sits just behind the cylinder block, so the cylinders are correctly straddled.
- **Wheels inside the cab** drops from 9 to **4**. Most of the earlier hits were trailing trucks sitting normally below the cab floor.
- **2-12-2 driver spacing** is fine. The gaps are even and clear.

## Fault patterns

| ID | Pattern | Arrangements | Sev |
|----|---------|--------------|-----|
| **A** | **Rear driver rises into the cab.** The last coupled wheel sits under the cab front and pokes up above the floor. This happens on big-driver arrangements with short wheelbases. | 2-6-0 Mogul, 4-6-2 Scotch Glider, 4-6-0 Ten-Wheeler, 4-4-2 Atlantic (clips the cab corner only) | MAJOR |
| **B** | **Articulated engine units touch.** Each engine's last driver rim meets the next engine's cylinder block with no visible gap. | 2-4-4-2, 4-4-4-4, 4-6-6-4 Little Boy, 2-10-10-2 Mallet (both bodies), 2-2-2-2-2 Triplex, 0-2-2-2-0 Triplex, 2-4-4-4-0 Triplex. The 2-6-6-2 Mallet has a small gap and is acceptable. | MOD |
| **C** | **4-wheel leading truck set too far back.** The rear lead axle sits behind the cylinders and almost reaches the first driver, so the truck doesn't straddle the cylinders. | 4-6-2 Scotch Glider, 4-6-0 Ten-Wheeler | MAJOR |
| **D** | **Trailing truck stops short of the cab,** leaving an empty overhang under it. Either the cab sits too far back or the truck sits too far forward. | 4-6-6-4 Little Boy, 0-8-4 (also mild on 4-10-0 Mastodon, which has no trailing truck) | MOD |
| **E** | **Reverse/lifting arm stands up above the running board,** reaching up towards the boiler. | 2-4-0 (worst), 2-6-0 Mogul, 4-4-2 Atlantic | MOD |
| **F** | **Steep Walschaerts rods on the blue-cylinder articulateds.** The expansion link is mounted high on the frame, so the eccentric and radius rods run as long steep diagonals down to the crank instead of near-horizontal. | 2-4-4-2, 4-4-4-4, 2-2-2-2-2, 0-2-2-2-0, 2-4-4-4-0 | MOD |
| **G** | **Long gap from the pony to the first driver.** The front end looks stretched and could be shortened by roughly one driver radius. | 2-4-0, 2-6-0 Mogul | MOD |
| **H** | **Possible stray wheel behind the pony.** A dark, wheel-shaped object sits under the back of the cylinder on 2-wheel-pony arrangements. It could be a leftover axle or just cylinder or drain-cock detail. | 2-6-2 Prairie, 2-6-0 Mogul, 2-4-0 | ? (Check) |

## Per-arrangement ledger

| Arrangement (radio) | Body | Result | Detail | Sev | Conf |
|---------------------|------|--------|--------|-----|------|
| 2-8-4 Berkshire (2 shots) | long | **Clean** | Pony under the cylinder front; trailing pair ends just short of the cab front (barely noticeable). | n/a | Sure |
| 2-8-4 High-Speed Berkshire | long | **Clean** | Drivers are close together but have clear flange gaps. | n/a | Sure |
| 4-8-4 Northern | long | **Clean** | Lead truck straddles the cylinders; trailing truck sits under the cab front, below the floor. | n/a | Sure |
| 0-10-4 | long | COS | No front wheels, so the cylinders overhang on their own. It reads slightly long, but that may be expected for an 0-x-x. | COS | Check |
| 2-10-4 Texas | long | **Clean** | | n/a | Sure |
| 4-10-0 Mastodon | long | D (mild) | Empty frame behind the last driver up to the cab, about one driver diameter long. | COS | Sure |
| 4-10-2 Southern Pacific | long | **Clean** | | n/a | Sure |
| 2-12-2 | long | **Clean** | | n/a | Sure |
| 4-12-2 Union Pacific | long | **Clean** | | n/a | Sure |
| 4-14-4 | long | **Clean** | | n/a | Sure |
| 2-4-4-2 Articulated | long | B, F | Front engine's 2nd driver touches the rear cylinder block. Trailing wheel is under the cab but below the floor, so that part is fine. | MOD | Sure |
| 4-4-4-4 Articulated | long | B, F | Same contact as the 2-4-4-2. Lead and trailing trucks are fine. | MOD | Sure |
| 2-6-0 Mogul | long | **A**, E, G, H? | Rear driver sits under the cab front and rises about ⅓ of its diameter above the floor. Long pony-to-driver gap. Lifting arm stands proud. | MAJOR | Sure |
| 2-4-0 | long | E, G, H? | Tall reverse arm reaches the boiler. Big gap from the pony to the first driver. Rear driver clears the cab, but the cab overhang behind it is empty. | MOD | Sure |
| S060 Wheelset (Car Changer) | long | **Clipping** | The large single driver overlaps the small coupled wheels in front of and behind it, and its splasher cuts into the boiler. The rear small wheel at the cab front reaches just above the floor. The radio was showing "ENABLE?" at the time, so this may be the preview state. | MAJOR | Sure |
| 2-6-6-2 Articulated Mallet | long | Near-clean | Small gap between the engines (acceptable). The reverse arm sticks up slightly. | COS | Sure |
| 2-2-2-2-2 Articulated Triplex | long | B, F | Both engine joints touch. The rear engine's driver reaches the cab floor line but no higher. Long empty frames between the single-driver engines. | MOD | Sure |
| 0-2-2-2-0 Articulated Triplex | long | B, F | Both engine joints touch. The rear driver sits under the cab, just below the floor. Rear valve gear runs under the cab steps. | MOD | Sure |
| 2-6-2 Prairie | short | Clean (H?) | Trailing wheel is under the cab, below the floor (correct). | n/a | Check |
| 2-10-10-2 Articulated Mallet | long | B | Front engine's 5th driver touches the rear cylinder. | MOD | Sure |
| 2-10-10-2 Articulated Mallet | short | B | Same as the long body. | MOD | Sure |
| 2-4-4-4-0 Articulated Triplex | short | B, F | Both engine joints touch. The rear driver sits under the cab front, right at floor level. | MOD | Sure |
| 4-8-2 Express | short | **Clean** | Lead truck straddles the cylinders; trailing wheel sits ahead of the cab. | n/a | Sure |
| 4-6-2 Scotch Glider | short | **A**, **C** | Rear lead axle sits well behind the cylinder, about ⅔ of a driver diameter in front of the first driver. The 3rd driver is half under the cab and rises above the floor; the cab is roughly half a driver diameter too far forward. | MAJOR | Sure |
| 4-6-6-4 Little Boy | short | B, D | Front engine's 3rd driver touches the rear cylinder. The trailing pair ends before the cab, leaving about one driver diameter of empty overhang. | MOD | Sure |
| 4-4-2 Atlantic | short | A (clip), E | Rear driver overlaps the bottom front corner of the cab. Tall lifting arm. Lead truck wheelbase is wide but does straddle the cylinders. | MOD | Sure |
| 4-6-0 Ten-Wheeler | short | **A**, **C** | Rear lead axle sits behind the cylinder, close to the first driver. The rear driver is mostly under the cab and rises about ⅓ of its diameter above the floor. | MAJOR | Sure |
| 0-8-4 | short | D | The trailing pair finishes ahead of the cab, leaving an empty overhang about one driver diameter long. | MOD | Sure |

## Totals

- **Clean:** 12 arrangements (Berkshire ×2 shots, High-Speed Berkshire, Northern, Texas, 4-10-2, 2-12-2, 4-12-2, 4-14-4, 4-8-2, Prairie with the H check, and the 2-6-6-2 is nearly clean).
- **MAJOR:** 4: 4-6-2 Scotch Glider, 4-6-0 Ten-Wheeler, 2-6-0 Mogul, S060 Wheelset.
- **MOD:** 13. **COS:** 3.

## Suggested repair order

1. **4-6-2 Scotch Glider and 4-6-0 Ten-Wheeler:** move the lead truck forward so it straddles the cylinders (C), and move the rear coupled wheel out from under the cab, or the cab back (A).
2. **2-6-0 Mogul:** the same rear-driver/cab conflict (A); also shorten the front end (G).
3. **S060 Wheelset:** a separate clipping investigation. First confirm whether "ENABLE?" was a preview.
4. **Articulated engine gap (B):** one shared minimum-clearance rule fixes 8 arrangements.
5. **Trailing-truck/cab alignment (D):** 4-6-6-4 and 0-8-4.
6. **Rod and arm proportions (E, F):** cosmetic but very visible.

## Needs another angle

- **H:** a low front three-quarter view of the 2-6-2, 2-6-0 and 2-4-0, to confirm whether there is a stray axle behind the pony.
- **0-10-4:** confirm the front overhang looks intended.
- **S060 Wheelset:** a screenshot after pressing Enable.
