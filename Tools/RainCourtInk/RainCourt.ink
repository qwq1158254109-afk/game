// 《青春卡牌》· 雨后天井    一次传入一份 C# 当前事实；Ink 不写回状态。
// phase: 0 窗畔经过，1 窗前动作，2 掀开告示，3 西廊重逢，4 接上开场白。
// retry_beat 是当下的重试节拍，不是 Heard（曾听见）。
// 知道地点不等于已经告诉他们；敲过拍子仍能回窗前提醒。读过告示不强制帮忙。
VAR phase = 0
VAR retry_beat = false
VAR notice = false
VAR tapped = false
VAR moved = false
VAR self_play = false

-> cue

=== cue ===
{ phase == 2: -> read_note }
{ phase == 3 && moved: -> west_line }
{ phase == 4 && moved: -> opening_line }
{ moved || phase < 0 || phase > 1: -> END }
{ phase == 1 && notice: -> move_line }
{ phase == 1 && not tapped: -> tap_line }
{ tapped: -> tap_line }
{ self_play: -> window_line }
{ retry_beat: -> retry_line }
-> start_line

=== start_line ===
「放学后，我们约在……操场？」 # Start
-> END

=== retry_line ===
「等等，操场不是还积着水吗？」 # Retry
-> END

=== window_line ===
「从头来。窗外的同学，下午好！」 # Window
-> END

=== tap_line ===
「咚，咚。对，就踩着这两拍！」 # Tap
-> END

=== move_line ===
「改西廊了？快，把话筒带上！」 # Move
-> END

=== read_note ===
「广播剧社试演：操场改至西廊。」 # Read
-> END

=== west_line ===
「嘘，给你留了最前面的位置。」 # West
-> END

=== opening_line ===
「放学后，我们约在西廊。你果然来了。」 # Agreement
-> END
