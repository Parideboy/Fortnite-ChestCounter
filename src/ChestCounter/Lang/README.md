# Translations

Every text of the window, the report, the overlay and the console lives in one of
the four files here, not in the code:

| File | Language |
| --- | --- |
| `fr.json` | French |
| `en.json` | English |
| `es.json` | Spanish |
| `ja.json` | Japanese |

Each file is a flat JSON object of `"key": "text"`, keys sorted, UTF-8 without
BOM, LF line endings, two-space indent, non-ASCII written as is (`é`, `宝`), not
as `\u` escapes. The four files are embedded in `ChestCounter.exe` (see
`ChestCounter.csproj`) and read once at startup by `Lang.cs`.

## Using a text in the code

```csharp
L.S("report.title")                        // "ChestCounter" text, no variable part
L.F("report.0_of_1", done, total)          // text with {0}, {1}… filled in
L.C(n, "report.chest")                     // "chest" / "chests", see below
```

`L.F` formats with `CultureInfo.CurrentCulture`, the same as `$"..."`, so the
figures of a text never depend on the language picked for the interface.

`L.C` uses `key.one` when the count calls for a singular and `key.other`
otherwise, with the rules of each language:

| Language | Singular for |
| --- | --- |
| French | 0 and 1 (`0 coffre`, `1 coffre`, `2 coffres`) |
| English, Spanish | 1 only |
| Japanese | a single form: `key.one` is used if it exists, else the English one |

A language missing a key, or a plural form, falls back to English, then to the
key itself, so a half-translated file never breaks the interface.

`L.T` and `L.Count` still take their texts inline. They are only for texts that
are not literals in the code (built from data, or written by the tests): app
texts belong in the JSON files.

## Keys

`<area>.<slug>`: the area is the lower-case name of the source file the text is
shown by (`report`, `overlay`, `tracker`, `gui`, `program`…) and the slug is a
short English reading of the text itself (`report.chests_in_total`). Page texts
keep the key the page already uses (`gui.total`, `gui.cleanup`) because the page
asks for them by that name. A slug is unique in its area; the same sentence
repeated in one area reuses the same key.

## Adding or changing a text

1. Add the key to `fr.json`, `en.json`, `es.json` (and `ja.json` when you have
   the Japanese), in sorted position.
2. Ask for it with `L.S`, `L.F` or `L.C` in the code.
3. `dotnet run --project tests/Regression` fails when a key is missing from
   `en.json`, unused, or when the four files disagree on the placeholders.

Rules the files must keep:

- the same placeholders, in the same languages: a `{0}` in English needs a `{0}`
  in French, Spanish and Japanese (the check compares the numbers used);
- a literal brace is written `{{` or `}}` in the JSON of a text used with `L.F`;
- `.one` always comes with `.other` (and the reverse);
- no text is left hard-coded in a `.cs` file.

## Adding a language

1. Copy `en.json` to `Lang/xx.json` and translate it.
2. In `Lang.cs`: add the code to `Codes`, to `Normalize` (with its native name if
   users can type it), to `NativeName`, to the culture chosen in `Set`, and add
   `["xx"] = ReadTexts("xx.json")` to `Translations`.
3. In `ChestCounter.csproj`, add `<EmbeddedResource Include="Lang\xx.json" LogicalName="xx.json" />`.

## Checking a change

```sh
dotnet run --project tests/Regression                              # texts, pages, report
dotnet run --project tests/Regression -- --artifacts-all /tmp/out  # every output, per language
```

`--artifacts-all <dir>` writes, in `<dir>/<language>/`, the report, both overlay
styles in their three states, the CSV, the window page, its texts and the console
output. Diffing two of those folders shows exactly what a translation change did.

## Machine-translated Japanese

The Japanese file was started from scratch: these texts were machine-translated
and have not been reviewed by a native speaker yet. Terminology follows the
texts that were already translated by hand (宝箱, お宝, リプレイ, オーバーレイ,
試合, 今回の起動).

```
analyzer.golden_chest_reward
analyzer.unknown_player
gamemodes.custom_match
gamemodes.not_on_the_season_s_map
gamemodes.not_the_regular_battle_royale
gui.activity
gui.add
gui.addBtn
gui.autoCloseText
gui.byHand
gui.career
gui.checkUpdate
gui.classic
gui.cleanup
gui.cleanupConfirm
gui.cleanupHelp
gui.clock
gui.clock12
gui.clock24
gui.clockAuto
gui.close
gui.closed
gui.compute
gui.copied
gui.copy
gui.counting_the_chests
gui.dataFolder
gui.deleteData
gui.demosMissing
gui.earlier_additions
gui.editChests
gui.errorLog
gui.estimate
gui.estimateHelp
gui.estimateNothing
gui.estimateTooFew
gui.estimate_matches
gui.footer
gui.footerWindow
gui.fortnite_is_closed_the_counter_closes
gui.h12
gui.h24
gui.help
gui.helpText
gui.hideOverlay
gui.home
gui.hud
gui.inGame
gui.inGameHelp
gui.inaccurate
gui.inaccurateWhy
gui.install
gui.issue
gui.keepData
gui.keepOpen
gui.keepReplays
gui.last
gui.lock
gui.manual
gui.manualHelp
gui.manualTotal
gui.match_in_progress_2
gui.matches
gui.moreInfo
gui.newVersion
gui.noActivity
gui.obs
gui.obsSteps
gui.offline
gui.ok
gui.opacity
gui.openReport
gui.overlay
gui.perMatch
gui.preview
gui.profile
gui.project
gui.quit
gui.quitConfirm
gui.removeEntry
gui.replays_folder_not_found
gui.report
gui.save
gui.settings
gui.showOverlay
gui.size
gui.squad
gui.squadHelp
gui.squadSub
gui.squadToggle
gui.style
gui.thisWeek
gui.thisWeekHelp
gui.times
gui.timesHelp
gui.timesLocal
gui.timesUtc
gui.total
gui.totalSub
gui.tray
gui.trayHelp
gui.uninstall
gui.uninstallConfirm
gui.unlock
gui.upAuto
gui.upOff
gui.upPrompt
gui.wClose
gui.wMax
gui.wMin
gui.wRestore
gui.waiting_for_a_match
gui.week
gui.welcome
gui.welcomeDone
gui.welcomeQuick
gui.welcomeText
gui.whatsNew
gui.withFortniteHelp
guiapi.already_counted_chests_on_average_chests
guiapi.open_this_file_in_your_browser
overlay.overlay_hidden_show_the_overlay_in
overlay.squad
program.check_in_fortnite_settings_game_replays
program.close_the_chest_counter_your_next
program.close_the_counter
program.fortnite_has_been_open_for_40
program.new_version_available_what_s_new
program.open
program.open_with_fortnite_not_possible_here
program.several_fortnite_accounts_recorded_replays_on
program.the_chest_counter_is_already_open
program.the_counter_keeps_counting_in_the
report.0_by_the_team_estimate
report.0_of_1
report.0_of_them_added_by_hand
report.1_every_0_chests
report.1_in_0
report.1_in_0_per_chest
report.1_in_0_per_chest_during
report.a_golden_chest_is_sent_to
report.a_teammate
report.about_1_in
report.all_season
report.all_weeks_combined_b_b_over
report.almost_certain
report.also_show_the_team_estimate
report.b_obtained_other_than_from_a
report.best_day
report.by
report.by_chest_type
report.by_the_end_of_the_hunt
report.by_the_end_of_the_week
report.chance
report.chance_it_dropped_for_you_this
report.chance_it_dropped_for_you_this_2
report.chance_you_ve_had_it
report.chest_out_of_your_sight
report.chests_in_total
report.chests_per_day
report.d_h_m_s
report.dddd_mmm_d
report.each_chest
report.each_chest_2
report.edit_my_number_of_chests
report.ends_in_0
report.every_chest_is_a_fresh_roll
report.expected
report.expected_not_announced_yet
report.experimental
report.footer_counts_the_chests_you_opened
report.fortnite_did_not_record_what_your
report.got_it
report.halfway_to_a_50_50_chance
report.how_is_this_calculated
report.in_0
report.inaccurate
report.including_added_by_hand
report.lasts_all_season
report.leaves
report.leaves_in
report.li_b_each_chest_is_independent
report.likely
report.low_reliability
report.maybe
report.mmm_d
report.mmmm_d
report.more_info
report.never_had_it_1_chance_in
report.next_treasure_hour_0
report.no_treasure_yet
report.none_yet_when_a_player_within
report.not_in_the_total
report.now
report.of_them_added_by_hand
report.of_which_destroyed_broken_instead_of
report.one_chance_in_two_within_0
report.opened_or_destroyed_by_you_0
report.player
report.prizes_not_revealed_yet_they_will
report.season
report.seen_in_your_replays
report.show_20_more
report.show_all
report.show_less
report.show_the_squad_total
report.since_the_hunt_started
report.squad_total
report.switch_profile_in_the_counter
report.the_chance_each_treasure_has_already
report.the_chance_you_ve_had_at
report.they_got_it_in_your_matches
report.this_outfit_leaves_in
report.this_week
report.tick_what_you_already_obtained_it
report.ticked_by_itself_seen_in_your
report.time
report.treasure_hour_live_now_until_0
report.treasures_found
report.treasures_found_2
report.unlikely
report.very_likely
report.very_unlikely
report.week
report.weekly
report.weekly_treasures_all_weeks_combined
report.where_your_treasures_come_from
report.why_do_some_treasures_have_a
report.why_is_this_number_low_it
report.you
report.you_0_by_your_teammates
report.your_chances
report.your_collection
tracker.analyzing_mb
tracker.cleanup_mib_freed
tracker.fortnite_did_not_record_what_your
tracker.match_in_progress_in_another_mode
tracker.match_in_progress_its_chests_will
tracker.match_over_analyzing_the_replay_mb
tracker.match_played_on_another_account_it
tracker.match_played_on_the_account_the
tracker.matches_chests_treasures
tracker.not_counted
tracker.obtained_other_than_from_a_chest
tracker.replay_analyzed.other
tracker.skipped_modes_other_than_the_season
tracker.squad
tracker.treasure_2.other
treasure.gizmo_any
treasure.gold_outfit
treasure.jam_track
treasure.loading_screen
treasure.pickaxe_or_back_bling
treasure.pirate_shop_access
treasure.vehicle_decal
```
analyzer.golden_chest_reward
analyzer.unknown_player
gamemodes.custom_match
gamemodes.not_on_the_season_s_map
gamemodes.not_the_regular_battle_royale
gui.activity
gui.add
gui.addBtn
gui.autoCloseText
gui.byHand
gui.career
gui.checkUpdate
gui.chest.one
gui.chest.other
gui.classic
gui.cleanup
gui.cleanupConfirm
gui.cleanupHelp
gui.clock
gui.clock12
gui.clock24
gui.clockAuto
gui.close
gui.closed
gui.compute
gui.copied
gui.copy
gui.counting_the_chests
gui.dataFolder
gui.deleteData
gui.demosMissing
gui.earlier_additions
gui.editChests
gui.errorLog
gui.estimate
gui.estimateHelp
gui.estimateNothing
gui.estimateTooFew
gui.estimate_matches
gui.footer
gui.footerWindow
gui.fortnite_is_closed_the_counter_closes
gui.h12
gui.h24
gui.help
gui.helpText
gui.hideOverlay
gui.home
gui.hud
gui.inGame
gui.inGameHelp
gui.inaccurate
gui.inaccurateWhy
gui.install
gui.issue
gui.keepData
gui.keepOpen
gui.keepReplays
gui.last
gui.lock
gui.manual
gui.manualHelp
gui.manualTotal
gui.match_in_progress_2
gui.matches
gui.moreInfo
gui.newVersion
gui.noActivity
gui.obs
gui.obsSteps
gui.offline
gui.ok
gui.opacity
gui.openReport
gui.overlay
gui.perMatch
gui.preview
gui.profile
gui.project
gui.quit
gui.quitConfirm
gui.removeEntry
gui.replays_folder_not_found
gui.report
gui.save
gui.settings
gui.showOverlay
gui.size
gui.squad
gui.squadHelp
gui.squadSub
gui.squadToggle
gui.style
gui.thisWeek
gui.thisWeekHelp
gui.times
gui.timesHelp
gui.timesLocal
gui.timesUtc
gui.total
gui.totalSub
gui.tray
gui.trayHelp
gui.uninstall
gui.uninstallConfirm
gui.unlock
gui.upAuto
gui.upOff
gui.upPrompt
gui.wClose
gui.wMax
gui.wMin
gui.wRestore
gui.waiting_for_a_match
gui.week
gui.welcome
gui.welcomeDone
gui.welcomeQuick
gui.welcomeText
gui.whatsNew
gui.withFortniteHelp
guiapi.already_counted_chests_on_average_chests
guiapi.open_this_file_in_your_browser
overlay.chest.one
overlay.chest.other
overlay.chest_2.other
overlay.match.other
overlay.overlay_hidden_show_the_overlay_in
overlay.squad
profiles.chest.other
profiles.match.other
program.check_in_fortnite_settings_game_replays
program.close_the_chest_counter_your_next
program.close_the_counter
program.fortnite_has_been_open_for_40
program.new_version_available_what_s_new
program.open
program.open_with_fortnite_not_possible_here
program.several_fortnite_accounts_recorded_replays_on
program.the_chest_counter_is_already_open
program.the_counter_keeps_counting_in_the
report.0_by_the_team_estimate
report.0_of_1
report.0_of_them_added_by_hand
report.1_every_0_chests
report.1_in_0
report.1_in_0_per_chest
report.1_in_0_per_chest_during
report.a_golden_chest_is_sent_to
report.a_teammate
report.about_1_in
report.all_season
report.all_weeks_combined_b_b_over
report.almost_certain
report.also_show_the_team_estimate
report.b_obtained_other_than_from_a
report.best_day
report.by
report.by_chest_type
report.by_the_end_of_the_hunt
report.by_the_end_of_the_week
report.chance
report.chance_it_dropped_for_you_this
report.chance_it_dropped_for_you_this_2
report.chance_you_ve_had_it
report.chest_2.one
report.chest_2.other
report.chest_3.one
report.chest_3.other
report.chest_4.other
report.chest_out_of_your_sight
report.chests_3
report.chests_in_total
report.chests_per_day
report.d_h_m_s
report.dddd_mmm_d
report.each_chest
report.each_chest_2
report.edit_my_number_of_chests
report.ends_in_0
report.every_chest_is_a_fresh_roll
report.expected
report.expected_not_announced_yet
report.experimental
report.footer_counts_the_chests_you_opened
report.fortnite_did_not_record_what_your
report.got_it
report.halfway_to_a_50_50_chance
report.how_is_this_calculated
report.in_0
report.inaccurate
report.including_added_by_hand
report.lasts_all_season
report.leaves
report.leaves_in
report.li_b_each_chest_is_independent
report.likely
report.low_reliability
report.match_2.one
report.match_2.other
report.maybe
report.mmm_d
report.mmmm_d
report.more_info
report.never_had_it_1_chance_in
report.next_treasure_hour_0
report.no_treasure_yet
report.none_yet_when_a_player_within
report.not_in_the_total
report.now
report.of_them_added_by_hand
report.of_which_destroyed_broken_instead_of
report.one_chance_in_two_within_0
report.opened_or_destroyed_by_you_0
report.player
report.prizes_not_revealed_yet_they_will
report.season
report.seen_in_your_replays
report.show_20_more
report.show_all
report.show_less
report.show_the_squad_total
report.since_the_hunt_started
report.squad_total
report.switch_profile_in_the_counter
report.text_2.one
report.text_2.other
report.text_3.one
report.text_3.other
report.the_chance_each_treasure_has_already
report.the_chance_you_ve_had_at
report.they_got_it_in_your_matches
report.this_outfit_leaves_in
report.this_week
report.tick_what_you_already_obtained_it
report.ticked_by_itself_seen_in_your
report.time
report.treasure_2.other
report.treasure_hour_live_now_until_0
report.treasures_found
report.treasures_found_2
report.unlikely
report.very_likely
report.very_unlikely
report.week
report.weekly
report.weekly_treasures_all_weeks_combined
report.where_your_treasures_come_from
report.why_do_some_treasures_have_a
report.why_is_this_number_low_it
report.you
report.you_0_by_your_teammates
report.your_chances
report.your_collection
tracker.analyzing_mb
tracker.chest.one
tracker.chest.other
tracker.chest_2.other
tracker.cleanup_mib_freed
tracker.fortnite_did_not_record_what_your
tracker.match.other
tracker.match_in_progress_in_another_mode
tracker.match_in_progress_its_chests_will
tracker.match_over_analyzing_the_replay_mb
tracker.match_played_on_another_account_it
tracker.match_played_on_the_account_the
tracker.matches_chests_treasures
tracker.not_counted
tracker.obtained_other_than_from_a_chest
tracker.replay_analyzed.other
tracker.skipped_modes_other_than_the_season
tracker.squad
tracker.text_2.one
tracker.text_2.other
tracker.text_3.one
tracker.text_3.other
tracker.text_4.other
tracker.text_5.other
tracker.treasure.one
tracker.treasure.other
tracker.treasure_2.other
treasure.gizmo_any
treasure.gold_outfit
treasure.jam_track
treasure.loading_screen
treasure.pickaxe_or_back_bling
treasure.pirate_shop_access
treasure.vehicle_decal
```
