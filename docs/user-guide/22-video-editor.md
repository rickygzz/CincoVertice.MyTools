# Video Editor

A window to cut a video and draw over it: keep the parts you want, take out the rest, speed up the slow parts, put parts or other videos on a second track, add titles and notes, arrows, boxes and blurs, music or a voice, and save the result as a new MP4 or GIF. It suits a screen recording made with **Ctrl+Alt+R** (see [Recording the screen](04-snipping.md#recording-a-video)), where a pause, a wrong click or a long wait should go. Open it from the tray menu, **Video editor**; each time opens another window. It has no hotkey at first: to give it one, add a line to `hotkeys.cfg`, as `OpenVideoEditor = Ctrl+Alt+Shift+V` (see [Hotkeys](02-hotkeys.md)).

![The video editor with a trip video cut into four parts on the timeline, a map close-up small in the corner from the second track, a title and an arrow drawn over the lake, and music on its own row; the parts and the music show their waveforms](images/video-editor.png)

The video you open is never changed: **Save as...** always writes a new file.

## Opening a video

Click **Open...** (**Ctrl+O**), or drop a video file on the window. The Open dialog starts in the folder of the video opened last, in any editor window, even after a restart; **Add sound...** does the same for sounds. The editor opens what Windows plays: MP4 (H.264), MOV, WMV and AVI files usually work. Some formats, such as HEVC or WebM, need a video extension from the Microsoft Store; when a file can't be opened, a message says why.

The window shows the frame at the playhead, the timeline under it, and the status bar at the bottom: the playhead's time, the length of what's kept and, once you've cut something, how many parts are left of how long a video.

## The timeline

The timeline shows the parts kept, one after the other, across its whole width, each as a strip of pictures from the video. The ruler above it gives the time, and the red line is the playhead. Between the ruler and the parts is the second track (see [Two tracks](#two-tracks)), empty until you put something there.

- **Move the playhead:** click on the timeline, or drag along the ruler (the times above the pictures) to look through the video. **Left** and **Right** move one frame, **Shift+Left** and **Shift+Right** one second, and **Home** and **End** go to the start and the end.
- **Play:** **Play** (**Space**) plays from the playhead, only the parts kept, and stops at the end; again to pause. It plays smoothly, with the sound: the video's own at its volume and the sounds added, and the drawings over the picture. Clicking on the timeline or stepping while it plays goes on playing from there; a change, such as a split, goes on playing what is made now.
- **Select a part:** click it. The part selected has a yellow border.
- **Zoom:** **Ctrl** and the mouse wheel zoom in and out around the pointer, down to one second across; **Ctrl++**, **Ctrl+-** and **Ctrl+0** (**View > Whole video**) do it around the playhead. Zoomed in, the wheel scrolls, a blue bar under the ruler shows which part of the video you see, and while playing the view follows the playhead.
- **Snapping:** whatever you drag (a part's edge, a part, a marker, a section, a drawing or a sound) snaps to the edges of the parts, the markers, the playhead, and the starts and ends of drawings and sounds when it comes within a few pixels of one; a dashed yellow line shows where. Hold **Shift** while dragging to place it freely, or turn it off with **View > Snap to edges, markers and the playhead**.
- **Time bar:** above the timeline, three boxes give the times of the start marker, the playhead and the end marker. Type a time (seconds such as `65.5`, `1:05.25`, or `1:02:05`) and press **Enter**, or use the arrows or **Up** and **Down** to move it one frame at a time. What you type is brought inside the video and never past the other marker. Beside them, **Length** says in seconds how long what the markers keep plays: the section you selected, or the whole video when the markers are at its ends (with minutes too from one minute up). The status bar says it as well, and with a part selected, how long that part plays. While you type in a box, the editor's one-key shortcuts (such as **S** and **Space**) are the box's. With a drawing or a sound selected, two more boxes give when it starts and ends (**Drawing from:** ... **to:**), to change the same way. **View > Time bar** hides it or shows it again.

## Cutting

- **Split** (**S**) cuts the part at the playhead in two, there. Put the playhead on the first frame you want to cut away, split, then put it on the first frame you want to keep and split again: the part between is now a part of its own. You can also right-click a part, of either track, where you want to cut it and choose **Split here**: the playhead goes there and the part is split. Right-clicked a few pixels from the playhead, it splits at the playhead, so a frame you found with the arrow keys stays the one split at.
- **Delete** (**Delete**) takes out the part selected, or, with none selected, the part at the playhead. The last part can't be deleted. With a drawing or a sound selected, it deletes that instead. You can also right-click a part and choose **Delete this part**.
- **Start and end markers:** the two blue markers, at the start and the end of the timeline, mark what you keep. Drag one in by its flag on the ruler, or by its line once it's moved in, or drag across the pictures to select a section, which puts both markers at its ends: what's outside the markers is shaded, and the window shows the frame the marker is on. Nothing is cut yet, but **Play** plays only between the markers: from the start marker (or from the playhead, when it's between them), stopping at the end marker. Clicking outside them while it plays stops there. Right-click a marker for:
  - **Split at both markers** (also on the right-click menu of a part, as **Split at both ends of the selection**), which makes the section between them a part of its own, selected, so **Delete** takes it out or **Speed** changes it.
  - **Split here**, which splits the part at the marker, so the shaded piece becomes a part of its own that you can right-click and delete. The other marker stays where it was.
  - **Cut the shaded parts**, which keeps only what's between the markers, as one step to undo.
  - **Put the markers back at the ends**.

  When you save with something shaded, the editor asks whether to cut it first; **No** saves it too.
- **Trim:** drag the edge of a part (the pointer becomes a double arrow, and grips mark the edges) to make it start later or end earlier. While you drag, the window shows the frame the part now starts or ends with. An edge can be dragged back over what you cut, up to the start or end of the video. Wherever part of the file is left out (where two parts meet, or before the first or after the last), a red label at the bottom of the timeline says how much, for example **2.50 s cut**; the one at the edge you drag turns yellow and changes as you go. With a part selected, the status bar says which part of the file it is and how much is left out before and after it.
- **Undo** (**Ctrl+Z**) and **Redo** (**Ctrl+Y**) go back and forth over every split, delete, trim and change of speed, and every change to a drawing or a sound; a drag is one step.

A part is never shorter than a tenth of a second, so a split very near the edge of a part does nothing.

## Speed

**Speed** plays the part selected, or with none selected the part at the playhead, faster or slower: from 0.25× (four times as long) to 16× (a sixteenth of the time). Split first to speed up only a wait, a long download or a slow install, and keep the rest as it is.

The part takes its new length on the timeline, with its speed in a label at its top left, and **Play** goes through it at that speed. While it plays, the sounds are played at that speed too, the video's and those added; in the video saved, the part has none of its own, and the sounds added play as they are. The status bar says the speed of the part you'd change, and **Speed** ticks it. Trimming a part keeps its speed.

A part at another speed is saved without sound: the other parts keep theirs. Saving it takes longer than a part at its own speed, since each of its frames is taken from the video one by one.

## Removing waits

**Find waits...** (**W**) looks through the video for waits: stretches where the picture doesn't change, as while a download or an install runs. The editor looks at the picture every half second, so a wait is at least that long. Anything that moves ends a wait, even the pointer or a blinking line where you type. It looks only through parts of the video you opened that play at their own speed, not blanks, parts at another speed or videos added. The bar at the bottom shows how far it got, and **Cancel** stops it.

![The Waits window: speed the waits up to 8 times or cut them out, keeping half a second at each end, and how much shorter the video gets](images/video-waits.png)

The waits found are hatched in orange on the timeline, and a window asks what to do with them:

- **Speed them up to** a speed you choose (8× at first), or **Cut them out**.
- **Keep at each end** a little of each wait as it is (half a second at first), so the change into and out of it doesn't jump.
- **Only waits of at least** a length you choose (2 seconds at first): shorter ones stay as they are.

The window says how many waits that changes, and how much shorter the video gets. **OK** applies it as one step, which **Undo** takes back; **Cancel** changes nothing.

## Two tracks

The second track, the row between the ruler and the parts, holds parts that play over the first track: where one of its parts plays, you see and hear it instead of the first track. Its parts can be anywhere in time, but never over each other, and they can go past the end of the first track, which makes the video longer.

- **Move a part up:** drag a part of the first track up into the second track, or right-click it and choose **Move to the second track**. It leaves a blank where it was, so the parts after it keep their times: a blank is black and silent, and shows as a dark part named **Blank**. Delete a blank to close the gap, or trim it to make it shorter or longer.
- **Move it along or back down:** drag a part of the second track left or right to play it at another time; it goes to the nearest time free if another part is there. Drag it down onto the first track, or right-click it and choose **Move to the first track**, to put it back between two parts: dropped on a blank it fills it, as much as it needs; dropped on a part it goes before it, or after it past the part's middle.
- **Add video...** puts another video file on the second track at the playhead, all of it, with its own pictures on the timeline and its name on its part. Use it for an intro, a clip from another recording, or a close-up. A video of another size is fitted to this one's size when you save. You can then move it down to the first track like any other part.
- A part of the second track is selected by a click, then split (**S**, at the playhead, while it's selected), trimmed by its edges, sped up (**Speed**) and deleted (**Delete**) as one of the first. Undo takes back every move.
- **Change the order of the first track:** click a part to select it, then drag it left or right. A yellow line shows where it will go: before the first part whose middle is past its own. The parts between close up behind it. A drag on a part that isn't selected selects a section, as before.
- **Picture in picture:** right-click a part of the second track and choose **Picture**, then a corner (**Small at the top left**, and so on) and a size: **Small** (a quarter of the video's width), **Medium** (a third) or **Large** (half). It keeps its own proportions, a little in from the edges, and the first track plays on around it. **Whole picture** puts it back over all of it. Use it for a webcam or a close-up over a screen recording.
- **Sound:** right-click a part of the second track and choose **Sound**, then **Its own sound only** (at first: the first track is silent while it plays), **Its sound and the first track's**, for commentary over a clip, or **The first track's sound only**.

A part of the second track that isn't over the whole picture, or doesn't have its own sound only, says so in its label on the timeline, and the status bar says so when it's selected. Each change is one step to undo.

A video added of another shape keeps its proportions, with black bars at the sides or at the top and bottom, in the window and in the video saved.

Drawings and sounds keep their times when parts move between the tracks, and play over both.

## Fades

A part can fade in from black at its start and fade out to black at its end, with its sound.

![A part's right-click menu open at Fade out, with 2 s ticked, and shaded wedges on the timeline where parts fade](images/video-editor-fades.png)

- Right-click a part, of either track, and choose **Fade in** or **Fade out**, then **0.5 s**, **1 s**, **2 s** or **3 s**, or **None** to take the fade away. The length it has is ticked; lengths longer than the part (less its other fade) are greyed out.
- On the timeline, a fade shows as a shaded wedge at the part's end, with a line that goes up as the picture brightens. The status bar says how long a selected part fades.
- **Two parts that meet dip to black between them:** fade out the first and fade in the next.
- The picture in the window is as dark as the fade at the playhead, while stopped and while playing, and the video saved is the same.
- The sound of the part fades with its picture. Sounds you added (music, a voice) fade only where the video itself starts or ends with a fade, so a dip between two parts leaves the music playing.
- A fade cut by a split stays on the piece that keeps that end. Each change is one step to undo.

A part of the second track fades only when it's over the whole picture: a part shown small in a corner doesn't. Where a part of the second track covers the whole picture, the first track's fade under it doesn't show. A part that plays over the first track with both sounds keeps its own sound at full volume during a fade.

## Drawing over the video

Everything the snip editor draws can go over the video: arrows, rectangles, the pens and the highlighter, numbered steps, texts, emoji and blurs (see [Snipping](04-snipping.md)). Titles and notes are drawings too: use the snip editor's **Text** tool.

- **Draw...** (**D**) opens the snip editor over the frame at the playhead, with its tools, colors and sizes, the same as for snips. Draw, then click **Done** (or close the window): what you drew goes over the video from the playhead, for three seconds. Crop, copy and save aren't there: the drawing belongs to the video.
- **When it shows:** each drawing is a purple bar in its own row, under the parts, named after what it has ("Arrow, Step"). Drag the bar to move it in time, or drag one of its ends to make it start or end at another time.
- **Place it:** drag it on the picture to move all of it. The one selected has a dashed yellow frame.
- **Change it:** double-click it, on the picture or on its bar: the snip editor opens over its first frame with what's drawn, to move, add, change or delete anything in it. Taking everything away deletes the drawing.
- **Delete it:** click it to select it, then **Delete**.

A drawing's times are those of the result, as the timeline shows them: cutting or trimming a part doesn't move the drawings, which stay at the same time. One past the end of what's kept isn't saved, and one going past it is shortened. A blur takes its color from the frame where its drawing starts, so it hides the same place for as long as it shows, even if the picture under it changes.

## Sound

Music, or a voice explaining what happens, goes in a row of its own at the bottom of the timeline, under the drawings.

- **Add sound...** asks for a sound file (MP3, WAV, M4A, WMA, AAC or FLAC: what Windows plays) and puts it at the playhead, until the end of the file or of the video, the sooner. Each sound is a green bar with its file's name.
- **Record voice** (**R**) records your voice from the microphone, from the playhead, while the video plays without sound, so you speak over what you see. A red bar grows on the sound row as it records. Press **Record voice** (now **Stop recording**), **R**, **Esc** or **Space** to stop; it also stops at the end marker, or when you click on the timeline. The recording becomes a sound where you said it, selected, as one step to undo, saved as a WAV file beside the video (*trip voice 1.wav*, then *2*, ...). Use headphones if the speakers are on, or the microphone hears them. Windows must let desktop apps use the microphone: **Settings > Privacy & security > Microphone**, turn on **Microphone access** and **Let desktop apps access your microphone**. Without a microphone, or without that, a message says so.
- **See where speech starts:** each sound bar shows how loud its sound is along it, and the parts of the video show their own sound along their bottom, so you can trim to where someone starts talking. A part at another speed shows it dimmer: it plays with sound, but is saved silent.
- **When it plays:** drag the bar to move it in time. Drag its end to make it stop sooner; drag its start to start later in the file, so a song's quiet first seconds go. Neither goes past the file's start or end.
- **Volume** sets how loud the sound selected is: 100%, 75%, 50%, 25% or Off. With no sound selected, it sets the video's own sound: turn it down under music, or off to take out a recording's noise. The button says whose volume it is.
- **Delete it:** click it to select it, then **Delete**.

As drawings, sounds keep their times in the result: cutting a part doesn't move them. The sound file must still be there when you save.

## Saving

**Save as...** (**Ctrl+S**) saves the parts kept, one after the other at their speeds, the second track's parts over them, blanks as black, with the drawings over everything. It first asks how: **MP4 video** or **GIF animation**, and its size and quality (see [Size and quality](#size-and-quality)). Click **Save as...** there, and it asks where, suggesting the video's name with "(edited)" in its folder. You can't save over the video you're editing.

- **MP4:** H.264, made with the encoder built into Windows, which uses the graphics card when it can. The video's own sound is kept with its parts (but for parts at another speed), at its volume, with the sounds added over it.
- **GIF:** saved as an MP4 first, then made a GIF as a recording is. A GIF has no sound.

Saving takes a while for a long video: the toolbar shows how far it got, and **Cancel** (or **Esc**) stops it without leaving a file. The title bar shows `*` after the name while there are changes not saved; closing the window, or opening another video, then asks first.

### Size and quality

A video saved can be much larger than the one you opened: Windows' encoder allows itself many more bits a second than most recordings need, and 90 seconds of a 2.5 MB lecture came out at 23 MB. Before asking where to save, a window lets you choose:

![The Save the video window for a 29-second result: MP4 video chosen over GIF animation, picture size Original (1920 × 1080), frame rate Original (30 fps), quality High, the Fit in field greyed out, and the estimate "About 11.3 MB (at most 26.5 MB)." above the Save as... and Cancel buttons](images/video-save.png)

- **Format:** **MP4 video** or **GIF animation**. Each keeps its own size and frame rate when you switch between them.
- **Picture size:** the video's own, or a smaller one in the same proportions (720p, 480p, ...). For a GIF, its width.
- **Frame rate:** the video's own, or fewer frames a second. A screen recording often looks the same at 15.
- **Quality** (MP4 only; greyed out for a GIF): **Best** is Windows' own rate for the height, as saves were before; **High**, **Medium** and **Small** take fewer bits; **Like the original** takes the rate of the video you opened; **Fit in a size** fits the video in the megabytes you give, for a mail or a chat that limits attachments. It says so when the size is too small for the video's length.

Under the choices, the window says how large the result would be. At once it gives the most an MP4 can take; then it saves a few seconds from the start, middle and end of the video with those choices, and says about how large the whole would be. That takes a few seconds, and is done again when you change a choice. The real size is usually within a quarter of it. The window remembers your choices, the format too, for the next save, in any window.

A GIF is often far larger than an MP4 of the same video, and takes much longer to save: a smaller width and fewer frames a second help most.

---

← Previous: [Keyboard](21-keyboard.md) | [Contents](README.md) | Next: [Notes](23-notes.md) →
