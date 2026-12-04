# Shock effects at the sound barrier

## Why
The player wants shockwaves when the missile breaks the sound barrier, looking as real as can be.

## What happens
- While the missile is near Mach 1 (about 0.92 to 1.12) in thick enough air, a soft vapour cone forms
  around its body and sweeps back as it speeds up. This is condensation, so it follows the Mach number,
  speeding up or slowing down.
- Each time it speeds up through Mach 1: a vapour ring is left where it crossed, a ripple that bends the
  light spreads from there at the speed of sound, a double bang sounds, and a nearby camera shakes.
  It must fall below Mach 0.95 before this can happen again.
- No damage. Nothing in very thin air, in space, or on loading a save that is already supersonic.
- A camera near the missile hears the bang at once; a distant one hears it late.

## Approaches
- **A. A true ray-marched volume shader.** The most realistic, but a new shader has to be compiled with
  the Unity editor (2019.4), which is not installed: several GB and a Unity account.
- **B. Layered see-through shells, plus Waterfall's distortion shader for the ripple (chosen).** The
  shells are thicker-looking where seen edge-on, as a real thin cloud is. No downloads. Without
  Waterfall the ripple is simply absent.
- **C. Particle sprites.** Cheap, but reads as smoke puffs rather than a shock.

## Left to the builder
Sizes, timings and strengths. They are guesses until flown.
