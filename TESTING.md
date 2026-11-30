# The Slorg: testing guide

How every mechanic works, and how to test each one quickly with dev mode.

> **Status:** everything compiles and every XML file is valid, but nothing has been run in RimWorld yet. Expect some bugs on the first load. When you find one, copy the **red lines from the debug log** (and what you were doing) back to me.

---

## 0. Setup

1. **Mods** (in this load order): Harmony → Core → Biotech → any other DLCs → **The Slorg**.
   - Put the repo folder in `RimWorld/Mods/` (the folder containing `About/`, `Defs/`, `1.6/` and so on).
2. **Options → Development mode: on.** This adds the bug icon (debug log) and the wrench icon (debug actions) to the top of the screen.
3. Start the game and **open the debug log right away**. Look for red errors that mention `Slorg`, `TheSlorg` or `kanid99.theslorg`.
   - Yellow warnings are usually harmless. Red errors are what I need.
4. **New colony:** on the faction screen, check that **Slorg Collective** is listed. It should be there by default.

### Debug actions (wrench icon → "The Slorg")

| Action | What it does |
|---|---|
| **Infect with nanoprobes** | Click a pawn to give them the visible nanoprobe infection |
| **Advance infection +30%** | Pushes an infection along |
| **Advance infection to stage 2** | Jumps an infection straight to stage 2 (implants and genes form) |
| **Complete infection now** | Finishes the infection immediately (turns them into a thrall) |
| **Make sleeper agent (active now)** | Gives a colonist hidden dormant nanoprobes, active immediately |
| **Force uprising on this map** | All sleepers on the map rise up now |
| **Sever from collective** | Click a drone to collapse it as if its queen fell |
| **Install full drone implant set** | Click a pawn to give them every Slorg implant |
| **Summon drone** (not a debug action) | Button on a captive queen's prisoner panel |
| **Trigger collective's call** | Click a colonist to start the "rejoin the collective" mental break |
| **Slorg raid (1500 pts)** | Normal Slorg raid |
| **Slorg raid with queen (6000 pts)** | Big raid that always includes the queen, if she's available |
| **Reveal Unicomplex** | Marks the Unicomplex as found (same as tracing the hive signal) |
| **Spawn queen core** | Places a queen core at the mouse position |
| **Max adaptation: bullets** | The Slorg resist 75% of bullet damage right away |
| **Clear adaptations** | Wipes every adaptation |
| **Log collective state** | Writes each Slorg faction, its queen, Unicomplex, adaptations and shared skills to the debug log |

Useful vanilla dev tools:
- **Tool: "Down pawn"** to down a colonist.
- **Research: "Finish all"** or the Slorg research tab.
- **Spawn thing: MedicineUltratech** (glitterworld medicine).
- **Time speed:** the dev-mode ultra speed button.

---

## 1. Xenotypes

| Xenotype | Where it comes from | Looks | Key genes |
|---|---|---|---|
| **Slorg drone** | Slorg raids and settlements, and completed infections | Pale grey, hairless, gaunt | Collective link (Assimilate), nanoprobes, drone conditioning, plus vanilla: never sleep, disease-free, tox resistance and more. **Not ageless.** |
| **Slorg queen** | Faction leader; very large raids | **Dark violet skin, silver tiara with glowing green gems** | Drone genes plus **Hive sovereign**, queen skin, ageless, robust, super-fast healing, extreme psychic ability |
| **Slorg thrall** | Anyone who succumbs to the infection or rises up as a sleeper | **Keeps their own look** | Collective link, nanoprobes, drone conditioning, reduced pain, dead calm, partial tox resistance |
| **Disconnected drone** | Freed drones (surgery, the core falls, or joining you) | Like a drone, but **hair grows back** (random hairstyle, and a beard where that fits) | Drone genes minus link and conditioning, plus **Severed link** |

**Drone conditioning** sets social impact, negotiation and trade to 0 and disables Social work. **Linked drones never have mental breaks.**

Genes are only the biology. **All Slorg technology is implants** (section 9). Thralls never have implants. Freed **thralls** lose their Slorg genes entirely and keep only *Severed link*.

**Test:**
- [ ] In the gene library (Xenotype editor on the colonist screen), check that all 4 xenotypes show with icons and readable descriptions.
- [ ] Start with a colonist set to **Slorg drone**. Within a few seconds a message should say their link has *burned out*, and they become a **disconnected drone**. Player Slorg are never linked.
- [ ] Put a disconnected drone in a **gene extractor**. It should refuse: *"Slorg nanoprobes destroy any extracted genetic material."*

---

## 2. The faction and raids

- **Slorg Collective**: permanent enemy, spacer tech, no trade.
- Raids mix **slorg drones** (melee: neural lash), **tactical drones** (ranged: disruptor beam) and a few **assault drones** (disruptor beam plus a lethal **plasma lance**). **Slorg spawn with no clothes, weapons or inventory.** Their implants are their gear.
- **Temperature:** dermal plating gives −40°/+40° comfortable temperature range and the nanoprobe gene −15°/+15°, so naked drones handle the cold and heat.
- Faction and settlement names are Slorg-style ("Unimatrix 42", "Cube 317", "Node K-204").
- **Slorg weapons down rather than kill** (except the plasma lance, below). They cause **neural shock**, which builds up per hit: pain, then −15%/−35% consciousness, then collapse. It fades over a few hours and does no physical damage. They can't show up before day 20 on the storyteller's own schedule. Debug raids ignore that.
- The faction's oldest surface settlement is renamed **Unicomplex**.

**Test:**
- [ ] World map: find the Slorg settlements, with Slorg-style names. None is marked Unicomplex until someone traces the hive signal (section 5c).
- [ ] Debug action **Slorg raid (1500 pts)**. Drones arrive and are grey, bald, and armed and dressed sensibly.
- [ ] Select a drone. The health tab should show **collective link (N drones)**, and the tooltip lists collective knowledge (skill, level, source drone).
- [ ] Their skills tab should show boosted levels (see section 4).

---

## 3. Assimilation: the nanoprobe infection

**How it works**
- Enemy drones look for **downed** enemies within 40 cells and use **Assimilate** on them.
- The infection runs in **three stages** and completes in about **4–6 in-game hours**. Bleeding is stopped the whole time, so the victim can't bleed out.

| Stage | When | What happens | Cure |
|---|---|---|---|
| **1. Neural takeover** | Severity 0–35% (~1.5–2 h untended) | The victim **switches to the Slorg** and fights like a drone, with no implants | **Any tend of 50%+ quality** cures it: capture them (they're hostile now), then tend |
| **2. Implants forming** | 35–80% | Ocular implant and dermal plating grow, and Slorg genes are written in | A **glitterworld-quality tend (above 100%)** knocks it **back to stage 1**, where a second good tend cures it. Or the **Purge nanoprobes** surgery. Implants stay either way. |
| **3. Almost assimilated** | 80–100% | Last stretch | **Only the Purge nanoprobes** surgery (Medicine 8, 1 glitterworld medicine) |
| **Complete** | ~4–6 h untended | Full **Slorg drone**: drone xenotype, drone implants, hairless, drops all gear. Nanoprobes **heal chronic conditions**. | **None.** Only disconnection (queen death, queen core) frees them. |

- **Tending slows it down**: while tended it progresses about 3/day slower (roughly 1–3/day instead of 4–6/day).
- **The queen's injection is instant**: her victim is a full drone on the spot.
- On completion the new drone **drops all clothing, weapons and inventory**.
- A cure returns the pawn to its original faction. **40% of cures only look cured** and leave a hidden sleeper agent (section 7).
- On completion:
  - **On your home map**: they attack the colony.
  - **Elsewhere**: they join the Slorg and leave.
  - **Your prisoner or slave**: 50/50 they break out hostile, or become a hidden sleeper (implants and genes silently dissolve).

**Test:**
- [ ] Raid, then down a colonist next to a drone. It injects them, you get a letter, and the colonist **turns hostile**.
- [ ] Health tab: *nanoprobe infection (neural takeover)*. Wounds should stop bleeding.
- [ ] **Stage 1 cure**: arrest the downed victim, tend them with any medicine and a decent doctor. They're cured and rejoin your colony.
- [ ] **Stage 2**: **Advance infection to stage 2**. Ocular implant and dermal plating appear, plus Slorg genes. A glitterworld tend (over 100%) drops it back to stage 1. Or run **Purge nanoprobes**: cured, genes gone, implants still there (cut them out with the removal bills).
- [ ] **Complete infection now**: full drone. Check it's hairless and that any chronic condition is gone.
- [ ] Spawn a raid with the queen, down a colonist near her. She injects them and they rise as a drone at once.

## 4. The collective (skills, stats, traits)

**How it works** (refreshes every 500 ticks, about 8 seconds)
- **Skills:** every linked drone of a faction uses the **highest level** any linked drone has, including drones off the map. Their own levels are unchanged underneath. Kill the source drone and the collective drops to the next best. You get a message when a skill is gained or lost in front of you.
- **Stats:** the *collective link* effect scales with drones on the **same map**:

  | Drones | Stage | Effect |
  |---|---|---|
  | 1 | isolated | −10% consciousness, −10% work speed, −20% learning, easier breaks |
  | 2+ | cluster | +5% work speed |
  | 5+ | unimatrix | +10% work, +10% learning, +5% consciousness |
  | 10+ | cube | +15% work, +20% learning, +10% consciousness, +5% manipulation |
  | 20+ | full collective | +25% work, +30% learning, +15% consciousness, +10% manipulation and moving |

  A **queen on the map counts as 10 extra drones.**
- **Traits:** these spread from the drone that naturally has them to all the others, unless they clash with a trait the drone already has: industrious, hard worker, tough, nimble, careful shooter, fast learner, great memory, quick sleeper, fast walker, jogger, steadfast, iron-willed. They're taken back when the source is gone.
- **Prisoners, slaves and severed drones are cut off.**

**Test:**
- [ ] Raid, then **Log collective state**: the log lists skills, their sources and shared traits.
- [ ] Compare one drone's Shooting against the best shooter's. They should match (or be higher).
- [ ] Kill the drone that provides a skill. You get a *"collective has lost…"* message, and the others drop.
- [ ] Hover the collective link label. It shows the drone count and *queen present* when she's there.

## 4a. Nanoprobe healing

**How it works**
- **Linked drones** (and anyone the moment they complete assimilation): every chronic condition is cleared, and every lost body part is replaced with a **Slorg prosthetic** (a whole lost arm becomes one prosthetic arm, not a pile of fingers). It happens within a few seconds.
- **Unlinked carriers of the nanoprobes gene** (freed queens, disconnected drones, drones bound to a queen): slowly. On average one chronic condition every **3 days** (`nanoprobeSlowCureMtbDays`) and one lost part every **2 days** (`nanoprobeLimbMtbDays`), with a message for your pawns.
- Cured conditions: anything the game marks chronic, plus the `nanoprobeCures` list (Alzheimer's, dementia, cataracts, bad back, frailty, artery blockage, asthma, carcinoma).
- The prosthetic works as well as the original part and isn't a removable implant: it's simply their body part now. Setting a drone free doesn't remove it.

**Test:**
- [ ] Give a freed queen or disconnected drone a bad back (dev: add hediff). Within a few in-game days it's cleared with a message.
- [ ] Shoot off a disconnected drone's arm (or use the dev tool to remove a part). Within a couple of days it has *Slorg prosthetic* on that arm and full use of it.
- [ ] Remove a part from an enemy drone during a raid: the prosthetic appears within seconds.

## 4a-2. Disease immunity

**How it works**
- Any pawn with **Slorg genes** (drones, queens, thralls, disconnected drones, bound drones; also someone at stage 2 of an infection) is **immune to disease**. New diseases are blocked the moment they'd be added, and existing ones are removed at the next collective refresh (a few seconds), with a message for your pawns.
- A disease is worked out from what's loaded, so other mods' diseases count too: anything the body builds immunity to, anything a disease event gives, anything marked as an infection or as making the pawn feel sick, anything whose label contains *aphasia* or *abasia* (`diseaseLabelMatches`), and the `diseaseNames` / `diseaseCures` lists in `Slorg_Collective.xml`. The Slorg's own conditions are never counted. The log says how many diseases were found at startup (*Slorg nanoprobes protect against N diseases*).

**Test:**
- [ ] Dev: give a disconnected drone or freed queen *paralytic abasia* (or flu). It's gone within seconds, with a message.
- [ ] A disease event that picks a Slorg colonist doesn't stick to them.
- [ ] Shoot a Slorg and leave the wound untended: no wound infection.
- [ ] The log at startup shows *[The Slorg] Slorg nanoprobes protect against N diseases.*

## 4b. Designations and adaptive physiology

**How it works**
- **Designations:** every drone is named like *Three of Nine of Unimatrix 07* (shown as *Three of Nine*). This applies to raid drones, Unicomplex drones, summoned drones and anyone who completes assimilation. Queens keep their names.
  - The health tab shows *hive designation*. For assimilated pawns it reads *formerly (their old name)*.
  - When a drone is freed (Sever link, the queen core falls, a bound drone is released, or it burns out joining you), an assimilated pawn **gets their old name back**. A hive-born drone gets a **new name with its number as a nickname** (e.g. *Annika 'Seven' Hansen*).
- **Adaptive physiology:** each hit a linked drone takes from a real weapon (not surgery, their own weapons or other Slorg) counts toward that damage type for its whole faction.
  - **12 hits:** 30% resisted. **24:** 55%. **36:** 75%. You get a *The Slorg have adapted to …* message when it goes up, and *Adapted* sometimes pops over drones as damage is reduced.
  - No hits of that type for **1 day**: the adaptation fades completely.
  - Shield-blocked hits don't count. Disconnected and severed drones don't adapt or resist.
  - The collective link tooltip lists current adaptations.

**Test:**
- [ ] Raid: drones show designations instead of names. Their health tab has *hive designation*.
- [ ] Down a colonist, let them be assimilated (**Complete infection now**). They become *X of Y*, and the health tab shows *formerly (their name)*. Capture and sever them: their old name comes back.
- [ ] Capture and sever a raid-born drone: it gets a fresh name with a nickname like *'Three'*.
- [ ] Shoot a raid with one weapon type. After ~12 hits a *have adapted to bullet* message appears, and the collective link tooltip shows *bullet: 30% resisted*.
- [ ] **Max adaptation: bullets**, then shoot a drone: much less damage. Hit them with melee or fire instead: full damage.
- [ ] Wait a day without shooting them: **Log collective state** shows the adaptation gone.

---

## 5. The queen

**How it works**
- She's the faction leader: *Slorg queen* xenotype, female, spacer gear, high skills.
- She joins **Combat raids of 5000+ points, 50% of the time**. The debug action forces it. When she's on your map you get a **"The Slorg queen is here"** letter.
- She's easy to spot: violet skin and a silver tiara set with green gems.
- **Anyone she injects becomes a full drone immediately.**
- **Killed or captured** on a map: every Slorg drone on that map is **severed from collective immediately**, and a captured queen's suppression meter appears at once. They're downed (consciousness capped at 10%) for **about 1.7–2.3 days**. You get a *Slorg queen fallen* letter.
- A **new queen** is raised straight away. She's a new pawn, not the same one.
- Severed drones that aren't operated on reconnect when it wears off.

**Test:**
- [ ] **Slorg raid with queen (6000 pts)**. A queen appears with the raid.
- [ ] Kill her. All drones on the map collapse, and the letter appears.
- [ ] **Log collective state**: there should be a new queen (off map).
- [ ] Run the raid with queen again: the new queen shows up.

---

## 5b. The captive queen

**How it works**
- **Capture the queen** (down her and arrest her). The drones on the map collapse as usual, and a new queen rises elsewhere, but **you keep her**.
- **Hold her like a dangerous entity.** She has a **queen suppression** meter that drains about 25% a day. Wardens automatically do the new **Suppress captive queen** job whenever she's under 80%. Each session adds 15%, plus 1.5% per Social level of the warden.
  - **50%+:** she obeys and can summon.
  - **Under 30% (*defiant*):** her bound drones start **silently and invisibly** implanting dormant nanoprobes into your colonists. It happens every ~3 days just under 30% and every ~12 hours at 0%. There's no message; only a **nanoprobe scan** finds it.
  - When enough sleepers build up, the **uprising** fires. Her bound drones join it, and **she breaks out of her cell**.
- Once she's no longer downed (the capture collapse lasts about 2 days), her panel shows a **Summon drone** button:
  - A drone walks in from the map edge and **joins your colony** with *bound to queen*: full drone genes and implants, no clothes, no mental breaks.
  - Cooldown **3 days**, at most **6** bound drones per queen. It needs **50%+ suppression** and her **control implant**.
- **If she escapes** (prison break, or you release her): **every bound drone turns hostile at once** and attacks the colony. You get a letter.
- If she **dies** or has her link cut with **Sever link** while the **queen core still stands**, the collective raises a new queen and **her bound drones turn hostile** too. Once the queen core is destroyed, they're freed instead.
- **Freeing her is worth it.** A queen cut from the hive with **Sever link** (while she's severed, right after capture) or by the fall of the queen core becomes a **Freed queen**:
  - She keeps her implants with **no risk of the collective's call**.
  - Her implants work as a **mechlink**, so she's a mechanitor, with **+6 mech bandwidth**, **+2 control groups**, and **×1.5 mech repair speed**.
  - She keeps being ageless, robust, extremely psychic, super-fast healing, disease-free and sleepless, plus her tiara and violet skin.
  - Her resistance drops, so she's recruitable.
  - Once she's your colonist, she can make and free drones of her own (section 5e).
- Your drones can't use Assimilate. Only the collective itself assimilates.

**Test:**
- [ ] Raid with queen, then down and arrest her. Wait for the collapse to end (or use dev mode to heal her).
- [ ] Select her: **Summon drone** is there. Use it, and a drone arrives and joins the colony with *bound to queen*.
- [ ] The button is disabled while she's downed, on cooldown, at 6 drones, under 50% suppression, or without her control implant.
- [ ] Her health tab shows *queen suppression* draining. Wardens visit her ("suppressing …") and it goes up.
- [ ] Let suppression drop below 30% with bound drones on the map. Over time, **Log collective state** shows hidden sleepers appearing, then an uprising: sleepers, bound drones and the queen all turn on you.
- [ ] Release her (or let her prison-break). The bound drones turn hostile and there's a letter.
- [ ] Kill a captive queen instead: her bound drones turn hostile (the core still stands).
- [ ] Capture a queen, then run **Sever link** on her while she's severed. She becomes a **Freed queen**: *A queen set free* letter, mechlink on her brain, and her bound drones turn hostile. Recruit her and check her mech bandwidth.

## 5c. The control implant and the hidden Unicomplex

**How it works**
- Every queen carries a **control implant** in her brain. It's what lets her command drones.
- **Extract control implant** surgery (Medicine 8, 2 of any medicine) takes it out **intact** as an item, leaving a small head wound. **Taking it from a queen kills her**, so her bound drones turn hostile and a new queen rises.
- **Install control implant** surgery puts it in any pawn, or a pawn can **use the item on themselves** (right-click it: *Implant control implant*). A colonist carrying it (or a **Freed queen** keeping her own) gets a **Trace hive signal** button.
- **The queen core is hidden** until then. No settlement is marked as the Unicomplex and no core spawns. **Trace hive signal** reveals which settlement is the Unicomplex (renamed, with a letter pointing at it on the world map). Then the core spawns when you attack it, and destroying it is the final victory.
- Anyone except a Freed queen who carries it risks **the collective's call**, as with any Slorg implant.

**Test:**
- [ ] Capture a queen, run **Extract control implant** (any medicine works). The item drops, the queen dies, and any bound drones turn hostile.
- [ ] Have a colonist right-click the item and self-implant it, or use the install surgery. **Trace hive signal** appears. Use it: a letter, and a settlement renamed *Unicomplex*.
- [ ] Attack the Unicomplex (or **Spawn queen core** plus **Reveal Unicomplex** for a quick test). The core is there.
- [ ] Before tracing, attacking the oldest Slorg settlement should show **no** core.
- [ ] Sever a captive queen who still has her implant: as a Freed queen she can Trace hive signal herself.

> Queens generated before this update don't have a control implant. Start a new game, or wait for a new queen to rise.

---

## 5d. The queen containment platform

**How it works**
- Research **Queen containment** (Slorg tab, 2000). Then build the **queen containment platform** (Security tab): 3×3, 200 steel, 120 plasteel, 3 advanced components, Construction 8, **600 W power**.
- **Load her:** with a colonist selected, right-click the platform and choose **Contain (queen) on the platform**. The queen must be **downed**: a downed enemy queen is captured on the spot, and a prisoner queen can be anesthetized first. The colonist carries her there.
- **While powered:** she's in **stasis**. Suppression is locked at 100%, no warden visits, and she doesn't eat, age or heal. The platform shows **Summon drone** (with the same rules, except being downed doesn't matter) and **Release from stasis**, which makes her an ordinary prisoner again.
- **Power failure:** you get a warning, and her suppression drains about 100% a day. After an hour without power she can **break free** at any moment: sooner the lower her suppression (about 2.5 hours on average at 0%, a day at 100%). She wakes healed of her wounds and starts a prison break. If she escapes, her bound drones turn hostile as usual.
- Below 30% suppression while unpowered, her bound drones can start seeding sleepers again. An uprising frees her from an unpowered platform, but not from a powered one.
- Destroying or deconstructing the platform drops her out as a prisoner.

**Test:**
- [ ] Research, build and power the platform. Down a queen (**Slorg raid with queen**), then right-click the platform with a colonist selected and contain her. She appears on the platform and a message confirms it.
- [ ] Select the platform: its inspect text shows her suppression at 100%. **Summon drone** works from the platform.
- [ ] Switch the platform off. A warning appears and suppression starts dropping. Within hours she breaks out with a letter, and a prison break starts.
- [ ] **Release from stasis**: she's dropped next to the platform as a normal prisoner.

---

## 5e. The freed queen's drones

**How it works**
- A **freed queen who is your colonist** gets the **Inject nanoprobes** ability (touch, 3 s, 1 hour cooldown). Freed queens in older saves get it within a few seconds of loading.
  - **Targets:** downed people, or your own colonists, prisoners and slaves. It won't work on Slorg, on bound drones, or on anyone with a nanoprobe infection (cure them first).
  - The target becomes a **full drone at once**: drone genes and implants, hairless, a designation, chronic conditions healed. They drop all clothes and gear. They join the colony **bound to her** (no mental breaks), and the collective never burns them out.
  - Converting a downed pawn from a non-hostile faction costs **40 goodwill** with that faction.
  - How many drones she can hold depends on her **collective implant** (section 5i). Without it she can't hold any.
- **Set a drone free** (button on the queen) lists her drones. Picking one:
  - removes their Slorg implants **without wounds**, and restores their **original xenotype, genes, hair, beard and name**;
  - returns them to **where they were**: a colonist stays a colonist; a prisoner or slave goes back to being your prisoner or slave; anyone else rejoins their old faction and heads for the map edge (an enemy is an enemy again).
  - Clothes and gear they dropped when converted stay where they fell.
- **If she dies** (or stops being your colonist), her drones are cut loose as **disconnected drones** that stay with the colony. They don't turn hostile.

**Test:**
- [ ] Get a freed queen into your colony (capture a queen, **Sever link**, recruit). Her abilities show **Inject nanoprobes**, and her gizmos show **Set a drone free** (disabled: no drones).
- [ ] Inject a colonist: they become *X of Y*, drone-pale, bald, naked, with implants and *bound to queen (her name)*. They keep working for you.
- [ ] Inject a prisoner, and a downed raider. Both join the colony as drones.
- [ ] Try a healthy enemy or a Slorg: refused with a message.
- [ ] **Set a drone free** on each: the colonist is back to normal (name, xenotype, hair, no implants, no wounds) and still a colonist; the prisoner is a prisoner again; the raider rejoins their faction and runs for the edge.
- [ ] Fill her collective to its limit, then try one more: refused.
- [ ] Kill the queen with drones around: they become disconnected drones and stay friendly.

## 5f. Queen gender and implant growth

**How it works**
- **Queens are always female.** Gaining *hive sovereign* or *liberated sovereign* (xenogerm, xenotype change, anything) turns a male pawn female: female body (fat, thin and hulk stay), a female head, no beard, and a message. Male queens already in a save are fixed within a few seconds of loading.
- **Grow implant** (button on a freed queen who is your colonist): pick one of the queen implants she doesn't have (dermal plating, ocular implant, shield emitter, beam emitter, neural lash, assimilation tubules, tactical cortex, plasma emitter, **transwarp coil**).
- **Slorg bionics** (same menu, one option per body part, ~6 hours each, `implantGrowthHours`): arm (shoulder) and leg 140%; eye and ear 135%; heart, lung, kidney, liver and spine 130%. The part is replaced like a vanilla bionic; Slorg implants already on that part or below it (beam emitter on that arm, ocular implant on that eye) are kept. Defined in `Defs/HediffDefs/Bionics_Slorg.xml`.
- **Transwarp coil** (queen only, torso): gives **Transwarp jump**: target any open, explored cell within **40 cells**; she vanishes and reappears there with a flash. No line of sight needed (walls are fine). 3-hour cooldown. Can't target fog, impassable cells or a cell with someone on it. Removable with *cut out transwarp coil*. Her health tab shows *growing implant (name, %)*. After **6 hours** (`implantGrowthHours`) it's installed and you get a message. One at a time. The control implant can't be grown.

**Test:**
- [ ] Implant a Slorg queen xenogerm into a male colonist: he becomes female, then (as a colonist) a freed queen.
- [ ] Her gizmos show **Grow implant**. Pick the beam emitter: *growing implant* appears and fills up; after 6 hours she has the **disruptor beam** ability.
- [ ] The button is disabled while growing, and once she has everything.
- [ ] The menu also lists **Slorg bionics** per body part (e.g. *Slorg bionic arm (left shoulder)*). Grow one: after ~6 hours that part is replaced and the health tab shows the bionic. Her beam emitter / neural lash on that arm is still there.
- [ ] A queen with a bionic or prosthetic arm doesn't get prosthetics "replacing" the hand or fingers under it, and no repeated "repaired her body" messages.
- [ ] Grow the **transwarp coil**: her abilities show **Transwarp jump**. Jump across a wall into a room: she's there instantly. Fogged cells are refused.

## 5g. The queen's tiara (helmet)

**How it works**
- The tiara is **apparel**: *queen's tiara*, Overhead layer, covering the full head. Every pawn with a queen gene (hive sovereign or liberated sovereign) wears one, **locked** (can't be removed). It replaces any helmet she had: the helmet is dropped. Queens in existing saves get it within a few seconds of loading.
- It has **no hit points** (never damaged, never wears out).
- **Stats:** armor 120% sharp, 60% blunt, 75% heat on the head; insulation +12°C cold and heat; vacuum resistance +100% (Odyssey only); toxic environment resistance +50%; social impact +20%; psychic sensitivity +25%; mech bandwidth +2.
- It can't be traded, smelted or worn by anyone else. If it's dropped or stripped (for example from her corpse), it **crumbles**. A non-queen who somehow gets one loses it at the next collective refresh.

**Test:**
- [ ] Select a queen: her gear tab shows *queen's tiara* with a lock. It's drawn on her head, and no other helmet can be put on her.
- [ ] Give a freed queen a helmet before updating: after loading, the helmet is on the floor and she's wearing the tiara.
- [ ] Check her stats: vacuum resistance (Odyssey), toxic resistance, social impact and psychic sensitivity include the tiara's bonuses.
- [ ] Kill a queen and strip the corpse: the tiara isn't dropped as an item.
- [ ] Send her outside in a vacuum (Odyssey): no vacuum exposure.

## 5h. Queen healing and moods

**How it works**
- **Wounds:** every open (non-permanent) injury on any queen heals by 15 severity per hour (`queenWoundHealPerHour`), so even a bad gunshot closes in 1-2 hours. Scars aren't affected. This is on top of her super-fast healing gene.
- **Chronic conditions and lost parts:** a queen's nanoprobes work at full strength, linked or freed: chronic conditions (bad back, cataracts and so on) are cleared and lost parts replaced with Slorg prosthetics within seconds, with a message for your queen.
- **Hive queen mood** (a queen linked to the hive, not captured or severed): +30 *one with the collective*, and **no negative mood thoughts at all**. Bad memories she had before are cleared.
- **Drones in a collective** (hive drones, and drones bound to a queen, including your freed queen's) get the same protection: **no negative mood thoughts**, and old bad memories are cleared. The freed queen herself still has normal moods (plus *free at last*).
- **Freed queen mood:** +20 *free at last*, permanently.
- The **Inject nanoprobes** and **Assimilate** abilities can now target wild men (the game's targeting treats wild men like animals).

**Test:**
- [ ] Shoot a freed queen (or dev: damage her). Her wounds visibly shrink and are gone within ~2 hours.
- [ ] A queen with a bad back loses it within a few seconds of loading this build, with a message.
- [ ] Freed queen's needs tab: *free at last* +20.
- [ ] One of her drones: its mood shows no negative thoughts (no hunger, darkness or "ate without table" penalties), and it never has a mental break.
- [ ] Enemy queen (raid): her needs tab shows *one with the collective* +30 and no negative thoughts.
- [ ] Down a wild man and use **Inject nanoprobes** on him with your freed queen: it works.

## 5i. The freed queen's collective

**How it works**
- **The collective implant** (queen only, on the brain): grown with **Grow implant**. The menu shows *The collective, level 1* or *Expand the collective to level N*, with drone count, risk, psylink and time (12 h × the level being grown, `collectiveGrowthHoursPerLevel`).

  | Level | Drones | Risk of losing herself (full collective) |
  |---|---|---|
  | 0 (no implant) | 0 | none |
  | 1 | 3 | none |
  | 2 | 6 | ~2.5% a day |
  | 3 | 10 | ~5% a day |
  | 4 | 15 | ~10% a day |
  | 5 | 20 | ~18% a day |

  Up to **3 drones** there's never any risk. Past that, the risk scales with how full the collective is (half the extra slots filled = half the listed risk). The implant's tooltip shows her current drones and risk. Tuning: `collectiveLevelDrones`, `collectiveSafeDrones`, `collectiveSuccumbMtbDays`.
- **Psylink:** each level grown also gives her **+1 psylink level** (Royalty, `collectiveGrantsPsylink`). With Vanilla Psycasts Expanded, that's a point to spend on its paths.
- **Shared mind:** while she holds at least one drone, she and her drones share the **best skill level** among them (her included). Messages say when the collective gains or loses a skill.
- **Link boosts** (*queen's collective (N minds)* on everyone's health tab; minds on the same map, the queen counting +2): 1-4 small (+5% work), 5+ growing (+10% work, +10% learning, +5% consciousness), 9+ strong (+15% work, +20% learning, +10% consciousness, +5% manipulation), 15+ great (+25% work, +30% learning, +15% consciousness, +10% manipulation and moving).
- **Losing herself:** she becomes a hive queen again (*Slorg queen* xenotype) at the head of a **brand new Slorg faction**, and she and all her drones turn hostile on the spot (*A new hive is born* letter). Their old lives can't be restored by setting them free any more. **Kill or capture her and the new hive is defeated** for good: no successor.
- Freed queens from before this build keep any drones they already had, but need the implant to make more.

**Test:**
- [ ] Freed queen without the implant: **Inject nanoprobes** is refused with a message about the collective implant.
- [ ] **Grow implant → The collective, level 1** (12 h). Letter on completion, *the collective (level 1)* on her brain, psylink +1.
- [ ] Inject 3 drones: her tooltip shows risk *none*. Each member has *queen's collective (N minds)*. A drone's skills tab matches the best of the group.
- [ ] Expand to level 2, inject a 4th+ drone: the tooltip now shows a daily risk.
- [ ] Dev: lower `collectiveSuccumbMtbDays` to 0.1 (or wait) to see her succumb: new faction, everyone hostile, letter. Kill her: *The rogue hive is gone*.

## 5j. Hive queen psycasts (Vanilla Psycasts Expanded)

Only with **Vanilla Psycasts Expanded** active (the defs load from `Mods/VPE` through `LoadFolders.xml`). Without VPE, none of this loads and nothing else changes.

**How it works**
- A new VPE path, **hive queen**, in the Psycasts tab. It's locked to pawns with the *liberated sovereign* gene (freed queens): "Freed Slorg queens only" for everyone else.
- Each level of her collective implant gives a psylink level, which is a VPE point to unlock psycasts. Each psycast needs the previous one.

| Level | Psycast | Effect | Cooldown |
|---|---|---|---|
| 1 | **Collective focus** | For a day, her collective counts as **+5 minds** for the link boosts (*collective focus* on her health tab) | 1 day |
| 2 | **Direct command** | Her drones within **25 cells** get *under direct command* for ~4 h: +25% moving, +20% sight, +10% consciousness, aiming time ×0.7 | 6 h |
| 3 | **Nanoprobe swarm** | Every open wound on her drones on the map heals by 20 | 12 h |
| 4 | **Neural shriek** | Every enemy within **9 cells** takes 30 neural shock | 6 h |
| 5 | **Transwarp** | Every drone of hers on the map is pulled to within a few cells of her | 12 h |

**Test:**
- [ ] With VPE: a freed queen's Psycasts tab shows the **hive queen** path. Another psycaster sees it locked.
- [ ] Grow the collective to level 1+: she has a point; unlock **collective focus** and cast it. Her drones' *queen's collective* count goes up by 5.
- [ ] **Direct command** near drones: they get *under direct command*.
- [ ] Hurt some drones, cast **nanoprobe swarm**: wounds shrink, with healing icons.
- [ ] **Neural shriek** next to raiders: they get neural shock.
- [ ] Spread drones across the map, cast **transwarp**: they appear around her.
- [ ] Without VPE: no errors in the log, and the game plays as before.

## 5k. Slorg tech: drones' bionics, salvage, the fabricator, and the call

**How it works**
- **Drones grow bionics:** bound drones and disconnected drones (your colonists with the nanoprobes gene, not queens) get **Grow bionic**: the same Slorg bionics as the queen, one at a time, ~6 hours. While it grows they have *growing bionic*: −30% work speed, −15% consciousness, −15% moving. The queen's growth (*growing implant*) has no penalty.
- **The queen shares her drones' knowledge** (since 0.9.30): she's part of her own collective, so she uses the best skill among her drones and they use hers.
- **Drones carry bionics now:** raid drones can spawn with Slorg bionic legs, hearts, spines, ears or lungs (assault drones most often).
- **Salvage:** *salvage Slorg bionic* surgery (Medicine 6, 1 medicine) on a patient with a Slorg bionic, usually a captured drone. The part is lost and a **salvaged Slorg bionic** drops. The vanilla *remove part* surgery also drops one.
- **Refurbish** (research **Slorg reverse engineering**, 3000): at a vanilla **fabrication bench**, *refurbish Slorg bionic X*: 1 salvaged bionic + 2 components + 5 plasteel → any Slorg bionic item (Crafting 6).
- **Slorg fabricator** (same research; Production tab; 3×1, 150 steel, 60 plasteel, 4 advanced components, 300 W): *make Slorg bionic X* from **20 plasteel + 2 advanced components**. **Only Slorg can work it** (anyone with Slorg genes: drones, freed queens, disconnected drones).
- **Install:** *install Slorg bionic X* surgery (Medicine 6), like a vanilla bionic.
- **The call:** a pawn **without Slorg genes** who carries any Slorg implant or bionic gets *whispers of the collective* (−4).
- **Inert nanoprobes** (your colonists, prisoners and slaves only): on average every **30 days** (`inertContractMtbDays`) the nanoprobes in their Slorg tech may wake (*Nanoprobes stirring* letter). The infection grows **10% a day** while they still carry the tech (`inertGrowthPerDay`); the call becomes −10, then −18 past 50%. At 100% they **become a drone** like a completed assimilation (hostile on your home map). Remove all their Slorg tech and it dies back 25% a day (`inertDecayPerDay`); **Purge nanoprobes** removes it at once.

**Test:**
- [ ] A disconnected or bound drone has **Grow bionic**; while growing, its health tab shows *growing bionic* and it works slower.
- [ ] Capture a drone with a Slorg bionic leg; run *salvage Slorg bionic*: salvage drops, leg missing (its nanoprobes may grow a prosthetic later).
- [ ] Research *Slorg reverse engineering*. At a fabrication bench, refurbish the salvage into a Slorg bionic arm; install it on a colonist.
- [ ] That colonist has *whispers of the collective* (−4).
- [ ] Dev: lower `inertContractMtbDays` to 0.1: *Nanoprobes stirring*, *inert nanoprobes* on the health tab growing; mood −10. Remove the bionic: it shrinks and disappears. Or Purge nanoprobes.
- [ ] Build the **Slorg fabricator**: a normal colonist can't do its bills ("requires…"), a drone or freed queen can.

## 6. Sever link surgery (freeing drones)

**How it works**
- Research **Neural severance** (Slorg research tab, hi-tech bench, 2500).
- Surgery **Sever collective link**: needs Medicine 10 and 2 glitterworld medicine. It's only offered while the drone is **severed**.
- On success: **disconnected drone**, resistance drops to ≤8 and will to ≤2, so they're easy to recruit.

**Test:**
- [ ] Kill the queen, capture a severed drone (arrest it while it's downed), and check the bill appears on the prisoner.
- [ ] Also try **Sever from collective** on any captured drone.
- [ ] After surgery: xenotype *disconnected drone*, no Assimilate ability, low resistance. Recruit them.
- [ ] Once recruited: no *burned out* message (already disconnected), and the gene extractor refuses them.

---

## 7. Sleeper agents and uprisings

**How it works**
- When a purge clears an infection completely, there's a **40% chance** it only *looks* cured. The pawn gets hidden **dormant nanoprobes**, which don't show on the health tab.
- After **1 day** of incubation, the sleeper starts injecting a colonist every **0.5–1.5 days**:
  - Target preference: **asleep or downed** colonists first, otherwise one who is alone (no awake colonist with line of sight within 12 cells).
  - The job shows as **"checking on [name]"**.
  - The victim becomes a sleeper too (with their own 1-day incubation).
  - **Clue:** a yellow message *"X was seen leaning over sleeping Y…"*. That's a 60% chance if someone awake could see, otherwise 10%.
- **Uprising:** when sleepers are **3 or more and at least 34% of free colonists**, they all become **thralls** at once and attack together. You get a *Slorg uprising* letter.
  - **50% chance** the collective backs them up with a raid **about 1 hour later** at 70% of a normal big-threat size.
- **Counter:** research **Nanoprobe detection** (1500), then the **Nanoprobe scan** surgery (Medicine 6, 1 glitterworld medicine, no anesthetic). It finds and purges dormant nanoprobes.

**Test:**
- [ ] **Make sleeper agent** on one colonist. Their health tab looks normal.
- [ ] Let time pass (at night is best). Watch their job report for *checking on…* and a possible witness message.
- [ ] **Log collective state**: shows the number of hidden sleepers on the map.
- [ ] Make 2 more sleepers, or wait. The uprising should fire on its own at the next refresh when the threshold is met, or use **Force uprising**.
- [ ] During an uprising: former colonists keep their looks, are now thralls, and attack. There's a letter, sometimes with *"A Slorg force is on its way"*, and then a raid about an hour later.
- [ ] **Nanoprobe scan** a sleeper: *Sleeper found* letter. Scan a clean pawn: *no nanoprobes*.

---

## 8. The queen core and planetary collapse

**How it works**
- **Once the Unicomplex has been located** with a control implant (section 5c), generating its map (attack it with a caravan) sets up the hive's heart:
  - a **queen core** (3×3, 4000 HP, glowing) at the map center;
  - **the queen, always**, and never a second one. If the reigning queen is elsewhere (another map, a caravan, the world), she **teleports in** with a green flash and a *The queen returns* letter. If she's dead or your prisoner, succession runs first and the new queen appears. While the Unicomplex map is open she won't be pulled into raids;
  - if you trace the hive signal while already on the Unicomplex map, all of this appears within a few seconds (no reload needed);
  - a garrison of **3 assault drones, 2 tactical drones and 3 melee drones** that defend the base;
  - **4 plasma turrets** (2×2, lethal plasma bolts, 32 range), **4 disruptor turrets** (2×2, neural shock bursts, 28 range), **10 regeneration alcoves** and **12 hive conduits** (glowing, drop plasteel/components when destroyed).
  - Turrets need no power, can't be claimed or deconstructed, and may explode when destroyed.
- It can't be claimed or deconstructed, so it has to be destroyed by damage.
- **When it's destroyed:**
  - every Slorg (drone, queen, thrall) on the **planet surface** becomes a **disconnected drone** with **no faction**, and the ones on maps are severed (downed about 2 days);
  - all other Slorg **surface** settlements are destroyed;
  - the Slorg can no longer raid surface maps (space maps are still allowed);
  - you get a *Queen core destroyed* letter.

**Test** (quick way):
- [ ] **Spawn queen core** on your own map, then destroy it with the dev *Destroy* tool or weapons.
- [ ] Letter appears, any Slorg on your map collapse and lose their faction, and the world map loses the Slorg surface settlements.
- [ ] Try a Slorg raid via the vanilla incident menu (Raid → Slorg). The faction should no longer be an option on a surface map.

**Test** (real way):
- [ ] Caravan to the Unicomplex and attack it. The core is at the map center, the **queen is there** next to it, and turrets, alcoves and conduits surround it.
- [ ] The garrison defends: assault drones use the plasma lance on your turrets and mechs. Plasma turrets can kill your colonists. Disruptor turrets down them.
- [ ] Kill the queen there. The drones on the map collapse (severed) as usual. The letter says her successor will be waiting **next time**: **no new queen appears during this visit.**
- [ ] Kill every drone but leave the core standing. The settlement is **not** marked defeated. Destroy the core to finish it.
- [ ] **Teleport test:** run **Slorg raid with queen (6000 pts)** on your colony, then, while she's on your map, send a caravan (or use dev mode) to attack the Unicomplex. She vanishes from your colony with a message and appears at the core with a letter. Only one queen exists (**Log collective state**).

---

## 9. Implants

**How it works**
- All Slorg tech is **implants**, which show on the health tab. Drones and queens are generated with them. **Players can't install them.**
- **Every implant can only come out by surgery** ("cut out …" bills, Medicine 6–10, 2 industrial medicine). Removal **always destroys the implant and injures the patient.**

| Implant | Part | Effect | Visual | Removal |
|---|---|---|---|---|
| **Ocular implant** | Eye | +15% sight, aiming time ×0.8 | Eyepiece with a red laser | 2 wounds near the eye |
| **Dermal plating** | Whole body | +35% sharp, +18% blunt, +20% heat armor, −5% moving | Bolted plates on the body and a cranial plate | **10 wounds all over, 80% scar, 25% death** |
| **Shield emitter** | Torso | Blocks ranged and explosive damage (60 pts), recharges, overloads for 15 s | Flash on hit | 3 wounds |
| **Assimilation tubules** | Hand | Tubule stab (3 plus 10 neural shock). Infections start at 15% (well into stage 1). | none | 2 wounds |
| **Beam emitter** | Arm | **Disruptor beam** ability: 22 neural shock, range 25, 4 s cooldown. Drones fire it at the nearest enemy in sight. | Green bolt | 3 wounds |
| **Plasma emitter** | Arm | **Plasma lance** ability: 26 burn, 70% armor penetration, range 30, 5 s cooldown. **Lethal.** | Orange bolt | 3 wounds |
| **Neural lash** | Arm | Melee: 9 blunt plus 18 neural shock. Used automatically in melee (no button, like a power claw). A pawn with a Slorg melee implant **never uses bare fists**: every unarmed hit is the lash or tubules. | none | 3 wounds |
| **Tactical cortex** | Brain | **+4 Shooting, +4 Melee** (on top of collective skills), +4 melee dodge | none | 2 wounds on the head, 10% death |

What each pawn kind gets:
- **Drone** (melee): plating, eye, tubules, neural lash. 30% chance each of shield and cortex.
- **Tactical drone**: plating, eye, shield, beam. Cortex 60%, tubules 50%.
- **Assault drone**: plating, eye, shield, beam, plasma emitter, cortex.
- **Queen**: all of them, plus the control implant.

**When drones kill:** drones fire the non-lethal disruptor by default. They switch to the **plasma lance** when the target is a mech, turret or other machine, when the drone itself is below 50% health, or when half or more of the Slorg on the map are downed.

**Test:**
- [ ] Raid, then select drones. The health tab lists the implants, and the drones show plates on their bodies plus a head plate and eyepiece.
- [ ] Shoot a shielded drone. There's a flash, no damage, and the shield % drops, then *Shield overloaded* and it recharges.
- [ ] Tactical drones fire **disruptor beam** bolts. Colonists they hit build up *neural shock* and collapse instead of dying. If drones only punch, tell me.
- [ ] Drones arrive naked and unarmed, and are hairless.
- [ ] Assault drones (Spawn a raid, or **Unicomplex**) fire the orange **plasma lance** at your turrets and mechs, and at colonists once they're losing. It burns and can kill.
- [ ] The skills tab of a drone with a tactical cortex shows +4 Shooting and Melee.
- [ ] Use **Install full drone implant set** on a prisoner, then run each *cut out* bill. The implant is gone and never drops as an item, and the patient takes wounds (many scars for the plating, sometimes death).

---

## 10. The collective's call

Only **free** Slorg hear it: drones bound to a queen (your freed queen's, or a captive queen's) never do, and nor does a freed queen.


**How it works**
- A **colonist who still carries any Slorg implant** (a freed drone you didn't strip of implants) sometimes hears the collective. It's about **once per 60 days per pawn**, and only while a Slorg faction still controls the world.
- They get the **Answering the collective** mental break and walk off the map to rejoin the Slorg (like a vanilla *give up and leave*). You get a letter. Arrest or down them before they leave.
- Cutting out all their implants makes them immune.

**Test:**
- [ ] Recruit a disconnected drone (or use **Install full drone implant set** on a colonist), then **Trigger collective's call**. They walk to the map edge.
- [ ] Cut out every implant, then leave them for a long time. It should never happen.

---

## 11. Known risks (please watch for these)

| Risk | What you'd see |
|---|---|
| The queen goes missing | After a big raid is generated but never spawns, *Log collective state* shows no queen, or a new one keeps being made |
| Freed drones behave strangely | After the core falls, factionless drones stand still or act oddly |
| Skill boost not applied | A drone's skills tab shows its own low level instead of the collective's |
| Drones don't inject | Downed colonists near drones never get infected (the AI hook didn't load) |
| Purge never possible | Glitterworld tends never reach 105% |
| Trait names | A red error mentioning `Tough` or `SpeedOffset` in `Slorg_Collective` |
| Colonist converting in a caravan | A colonist who completes the infection while travelling turns hostile inside your caravan |
| Plating not drawn or misplaced | Drones look plain, or plates float off the body. The body-overlay renderer is custom. |
| Beam never used by the AI | Tactical drones never fire cutting beams |
| Shield blocks too much or too little | Tell me what got through or what didn't |
| Contained queen not drawn | The platform looks empty while its inspect text says it's holding her. The queen is drawn by custom code. |
| Contain option missing | Right-clicking the platform with a colonist selected offers nothing, even with a downed queen on the map |
| Odd designation display | A drone's full name reads strangely (e.g. the designation shows twice). Screenshot the name. |
| Adaptation too strong | Weapons feel useless against a raid. Send the *Log collective state* output. |

---

## 12. Tuning without recompiling

| File | What's in it |
|---|---|
| `Defs/SlorgDefs/Slorg_Collective.xml` | Refresh rate, queen raid threshold and chance, queen bonus, **sleeper, captive and uprising numbers**, collective's call frequency, shareable traits |
| `Defs/HediffDefs/Hediffs_Slorg.xml` | Infection speed, purge threshold and amount, severance length |
| `Defs/HediffDefs/Hediff_CollectiveLink.xml` | Collective stat stages |
| `Defs/FactionDefs/Faction_Slorg.xml` | Raid composition, earliest raid day |
| `Defs/PawnKindDefs/PawnKinds_Slorg.xml` | Drone and queen gear, skills, resistance |
| `Defs/RecipeDefs/Recipes_Slorg.xml` | Surgery costs and skill requirements, including implant removal |
| `Defs/HediffDefs/Implants_Slorg.xml` | Implant stats, shield strength, weapon damage, removal wounds and death chance |
| `Defs/ResearchProjectDefs/Research_Slorg.xml` | Research costs |

After editing XML, restart RimWorld. There's no need to rebuild the DLL.
