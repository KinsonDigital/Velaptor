# 8BitDo SN30 Pro for Android — Not Detected Over USB on Linux

The SN30 Pro for Android works fine over Bluetooth, but when you plug it in with a USB cable, Linux often acts like nothing happened at all. This page explains why — there are actually **two independent causes** — and how to fix both.

## TL;DR

1. **The controller sleeps into an invisible USB mode.** Asleep, it is not a game controller as far as Linux is concerned — press a button (e.g. `Start`) to wake it before or after plugging in the cable.
2. **fwupd destroys the working mode ~1 second after every plug-in.** fwupd's `ebitdo` plugin opens the controller to sniff for firmware updates, which kicks the kernel driver off the device. The driver never comes back, so the controller is dead until you replug (and then it gets killed again).

The fix for (2) is a single line in `/etc/fwupd/fwupd.conf`:

```ini
[fwupd]
DisabledPlugins=ebitdo
```

Then `sudo systemctl restart fwupd`. Full instructions below.

## The Problem

### Cause 1: The controller has two USB identities

The SN30 Pro for Android presents itself as one of two completely different USB devices depending on whether it is asleep or awake:

| USB ID | State | What Linux sees |
|---|---|---|
| `2dc8:301c` | **Asleep** ("IDLE") | A vendor-only HID device with **zero buttons and zero axes**. The kernel creates no input device at all. The controller is invisible to SDL and to Velaptor. |
| `2dc8:2101` | **Awake** | A normal HID gamepad. The kernel creates a real input device (`/dev/input/jsN`). Everything works. |

Plugging in the cable does **not** wake the controller. If it was asleep when you plugged it in, it stays asleep — you get the `301c` "IDLE" device and nothing else. This identity is the controller's configuration/firmware-update channel (8BitDo's own tools talk to it there), not a gamepad.

**How to wake it:** press a button on the controller — `Start` works. It re-enumerates as `2dc8:2101` and becomes a real gamepad.

**How to tell which state it is in:**

```bash
lsusb | grep -i 2dc8
```

- `2dc8:301c` = asleep — invisible to the OS, nothing will detect it
- `2dc8:2101` = awake — visible and usable

You can also watch the kernel create (or not create) the input device:

```bash
journalctl -k --no-pager | grep -i "2dc8"
```

For the awake identity you should see `input: ... as .../input/inputN` lines; for the asleep identity, none.

### Cause 2: fwupd's `ebitdo` plugin kills the awake controller

fwupd is Fedora's firmware-update daemon. On every USB plug-in, plugins that recognize a device open it to check for firmware-update support. fwupd ships an `ebitdo` plugin that recognizes classic 8BitDo controllers — and its quirk file explicitly lists this controller:

```ini
# SN30 Pro for Android
[USB\VID_2DC8&PID_2101]
Plugin = ebitdo
```

(source: `plugins/ebitdo/ebitdo.quirk` in the fwupd source tree)

When you plug the controller in while it is awake, this happens:

1. The kernel binds `hid-generic` and creates `/dev/input/jsN`. The controller works for about **one second**.
2. fwupd's `ebitdo` plugin opens the device via libusb and claims its interface. Claiming an interface **forces the kernel to detach the driver** (`hid-generic`).
3. fwupd sends the old "eBitDo" firmware handshake. Modern 8BitDo firmware does not answer it, so the probe fails — you'll see this in the log:
   ```
   fwupd: failed to add device .../3-5.3.4.2: failed to setup: unexpected device response
   ```
4. fwupd releases the device — but **the kernel never re-binds a driver after a usbfs claim**. The input device is gone. The controller is dead until you replug it.

So the controller is only visible in a ~1 second window after each plug-in. That is why detection seemed random: Velaptor only saw it if it happened to initialize inside that window.

### Why other controllers are unaffected

- **Xbox One / Series and PS5 DualSense controllers:** fwupd has no plugin that recognizes them, so it never opens them. Their drivers are never kicked. (Verified: the Xbox One controller was plugged into the exact same port where the 8BitDo gets killed, and fwupd never touched it.)
- **Other 8BitDo controllers:** the `ebitdo` quirk list only matches specific USB IDs (e.g. `2100/2101`, `6000/6001/6002`, `5006`, `9012`). Other 8BitDo USB identities — like the asleep `301c` "IDLE" mode — are not on the list, so fwupd ignores them. Controllers used over Bluetooth are never touched either, because fwupd only probes USB devices.

In short: this controller is the unlucky combination of a vendor fwupd *does* probe, a mode where there is exactly one working interface to steal, and being the 8BitDo you actually use over USB.

## The Fix

### Step 1: Make sure the controller is awake

Wake the controller by pressing a button (`Start`), then plug in the cable (or replug it). Verify:

```bash
lsusb | grep -i 2dc8      # should show 2dc8:2101
ls /dev/input/js*         # should list a js device
```

If `lsusb` shows `2dc8:301c`, press a button and check again.

### Step 2: Disable the `ebitdo` plugin in fwupd

Edit `/etc/fwupd/fwupd.conf` (`sudoedit /etc/fwupd/fwupd.conf`) and make it contain exactly:

```ini
[fwupd]
DisabledPlugins=ebitdo
```

Then restart fwupd:

```bash
sudo systemctl restart fwupd
```

This disables only fwupd's 8BitDo plugin. fwupd keeps running normally for everything else (Logitech devices, UEFI/BIOS updates, etc.).

### Step 3: Verify the controller survives

With fwupd **running**, replug the controller (awake) and wait ~10 seconds:

```bash
ls -l /dev/input/js*                                              # still exists?
journalctl -u fwupd --since "-2 min" | grep -i "failed to add"    # no more "3-5.3.4.2" entries
```

If `js0` (or similar) still exists after a minute with fwupd running, the fix is in. It persists across reboots.

### Step 4: Test in Velaptor

Launch Velaptor with the controller awake and plugged in. The `Controllerdeviceadded` event should fire within a second of the plug-in (no waiting — an old 5-second sleep in the event handler has been removed).

## What Does *Not* Work (pitfalls)

- **`DisabledDevices=<guid>` in fwupd.conf does nothing.** The docs suggest blocking devices by GUID, but in fwupd's source the disabled check runs *after* `fu_device_setup()` — the probe (and the damage) already happened by then. Verified against fwupd 2.1.10: `src/fu-engine.c` calls `fu_device_setup()` and then `fu_engine_add_device()`, and the GUID check lives inside `fu_engine_add_device()`.
- **There is no udev rule that stops fwupd.** fwupd reads no "ignore this device" udev tag; it runs as root, so permission tricks don't apply either. `DisabledPlugins` is the supported mechanism.
- **Replugging "later" doesn't help while fwupd is active.** The kernel driver never re-binds after fwupd releases the device, so the controller stays dead until you replug — and gets killed again ~1 second later. The only durable fix is disabling the plugin.
- **A mapping record in `game-controller-db.txt` is not needed for this controller.** SDL 2.32 auto-generates a standard-gamepad mapping for it at runtime (`SDL_IsGameController` returns true with no user-provided mapping). The event chain was verified end-to-end with the SDL build Velaptor ships.

## Diagnosing It Yourself (if it breaks again)

Quick reference for the commands used to pin this down:

```bash
# Which identity is the controller in right now?
lsusb | grep -i 2dc8

# What did the kernel do at the last few plug-ins?
journalctl -k --no-pager | grep -iE "2dc8|usb disconnect"

# Is the kernel driver still bound? (none = something claimed the interface)
readlink /sys/bus/usb/devices/*/3-5.3.4.2:1.0/driver 2>/dev/null
# 'usbfs' as the driver = a userspace process (fwupd) holds the device

# What did fwupd do?
journalctl -u fwupd --no-pager | grep -i "failed to add"

# Who currently holds the raw USB device?
lsof /dev/bus/usb/003/<devnum> 2>/dev/null
```

The tell-tale signature of the fwupd problem: the input device (`/dev/input/jsN`) appears at plug-in and disappears roughly one second later, with `Driver=[none]` (or `usbfs`) on the interface and no kernel disconnect logged.

## References

- fwupd `ebitdo` plugin and its quirk list: [fwupd source, `plugins/ebitdo/`](https://github.com/fwupd/fwupd/tree/main/plugins/ebitdo) — the `USB\VID_2DC8&PID_2101` entry is the SN30 Pro for Android.
- The failed-probe error string comes from `plugins/ebitdo/fu-ebitdo-device.c` ("unexpected device response").
- SDL only reports `SDL_CONTROLLERDEVICEADDED` for devices it can map as a game controller (`SDL_IsGameController`), which SDL 2.32 satisfies automatically for this controller's standard gamepad HID descriptor.
