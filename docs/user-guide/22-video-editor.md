# Video Editor

A window to cut a video and put text over it: keep the parts you want, take out the rest, speed up the slow parts, add titles and notes, arrows, boxes and blurs, music or a voice, and save the result as a new MP4 or GIF. It suits a screen recording made with **Ctrl+Alt+R** (see [Recording the screen](04-snipping.md#recording-a-video)), where a pause, a wrong click or a long wait should go. Open it from the tray menu, **Video editor**; each time opens another window. It has no hotkey at first: to give it one, add a line to `hotkeys.cfg`, as `OpenVideoEditor = Ctrl+Alt+Shift+V` (see [Hotkeys](02-hotkeys.md)).

The video you open is never changed: **Save as...** always writes a new file.

## Opening a video

Click **Open...** (**Ctrl+O**), or drop a video file on the window. The Open dialog starts in the folder of the video opened last, in any editor window, even after a restart; **Add sound...** does the same for sounds. The editor opens what Windows plays: MP4 (H.264), MOV, WMV and AVI files usually work. Some formats, such as HEVC or WebM, need a video extension from the Microsoft Store; when a file can't be opened, a message says why.

The window shows the frame at the playhead, the timeline under it, and the status bar at the bottom: the playhead's time, the length of what's kept and, once you've cut something, how many parts are left of how long a video.

## The timeline

The timeline shows the parts kept, one after the other, across its whole width, each as a strip of pictures from the video. The ruler above it gives the time, and the red line is the playhead.

- **Move the playhead:** click on the timeline, or drag along the ruler (the times above the pictures) to look through the video. **Left** and **Right** move one frame, **Shift+Left** and **Shift+Right** one second, and **Home** and **End** go to the start and the end.
- **Play:** **Play** (**Space**) plays from the playhead, only the parts kept, and stops at the end; again to pause. It plays smoothly, with the sound: the video's own at its volume and the sounds added, and the texts over the picture. Clicking on the timeline or stepping while it plays goes on playing from there; a change, such as a split, goes on playing what is made now.
- **Select a part:** click it. The part selected has a yellow border.
- **Time bar:** above the timeline, three boxes give the times of the start marker, the playhead and the end marker. Type a time (seconds such as `65.5`, `1:05.25`, or `1:02:05`) and press **Enter**, or use the arrows or **Up** and **Down** to move it one frame at a time. What you type is brought inside the video and never past the other marker. Beside them, **Length** says in seconds how long what the markers keep plays: the section you selected, or the whole video when the markers are at its ends (with minutes too from one minute up). The status bar says it as well, and with a part selected, how long that part plays. While you type in a box, the editor's one-key shortcuts (such as **S** and **Space**) are the box's. With a drawing, a text or a sound selected, two more boxes give when it starts and ends (**Drawing from:** ... **to:**), to change the same way. **View > Time bar** hides it or shows it again.

## Cutting

- **Split** (**S**) cuts the part at the playhead in two, there. Put the playhead on the first frame you want to cut away, split, then put it on the first frame you want to keep and split again: the part between is now a part of its own.
- **Delete** (**Delete**) takes out the part selected, or, with none selected, the part at the playhead. The last part can't be deleted. With a text, a drawing or a sound selected, it deletes that instead. You can also right-click a part and choose **Delete this part**.
- **Start and end markers:** the two blue markers, at the start and the end of the timeline, mark what you keep. Drag one in by its flag on the ruler, or by its line once it's moved in, or drag across the pictures to select a section, which puts both markers at its ends: what's outside the markers is shaded, and the window shows the frame the marker is on. Nothing is cut yet, but **Play** plays only between the markers: from the start marker (or from the playhead, when it's between them), stopping at the end marker. Clicking outside them while it plays stops there. Right-click a marker for:
  - **Split at both markers** (also on the right-click menu of a part, as **Split at both ends of the selection**), which makes the section between them a part of its own, selected, so **Delete** takes it out or **Speed** changes it.
  - **Split here**, which splits the part at the marker, so the shaded piece becomes a part of its own that you can right-click and delete. The other marker stays where it was.
  - **Cut the shaded parts**, which keeps only what's between the markers, as one step to undo.
  - **Put the markers back at the ends**.

  When you save with something shaded, the editor asks whether to cut it first; **No** saves it too.
- **Trim:** drag the edge of a part (the pointer becomes a double arrow, and grips mark the edges) to make it start later or end earlier. While you drag, the window shows the frame the part now starts or ends with. An edge can be dragged back over what you cut, up to the start or end of the video. Wherever part of the file is left out (where two parts meet, or before the first or after the last), a red label at the bottom of the timeline says how much, for example **2.50 s cut**; the one at the edge you drag turns yellow and changes as you go. With a part selected, the status bar says which part of the file it is and how much is left out before and after it.
- **Undo** (**Ctrl+Z**) and **Redo** (**Ctrl+Y**) go back and forth over every split, delete, trim and change of speed, and every change to a text, a drawing or a sound; a drag is one step.

A part is never shorter than a tenth of a second, so a split very near the edge of a part does nothing.

## Speed

**Speed** plays the part selected, or with none selected the part at the playhead, faster or slower: from 0.25× (four times as long) to 16× (a sixteenth of the time). Split first to speed up only a wait, a long download or a slow install, and keep the rest as it is.

The part takes its new length on the timeline, with its speed in a label at its top left, and **Play** goes through it at that speed. While it plays, the sounds are played at that speed too, the video's and those added; in the video saved, the part has none of its own, and the sounds added play as they are. The status bar says the speed of the part you'd change, and **Speed** ticks it. Trimming a part keeps its speed.

A part at another speed is saved without sound: the other parts keep theirs. Saving it takes longer than a part at its own speed, since each of its frames is taken from the video one by one.

## Text over the video

Texts go on a layer of their own, over the picture: a title at the start, a note on what a click does, a label on a part of the screen.

- **Add text** (**T**) asks what the text says, then puts it at the playhead for three seconds, near the bottom of the picture. In the window that asks, **Enter** starts a new line and **Ctrl+Enter** is OK. You also choose its **Size** (how high a line is, as a part of the picture's height, so it looks the same at any size), its **Color**, and whether it has a **dark box** behind it, so it reads over any picture; without the box, it has a shadow.
- **Place it:** drag the text on the picture. The picture shows the texts showing at the playhead; the one selected has a dashed yellow frame.
- **When it shows:** each text is a blue bar in the row under the parts. Drag the bar to move it in time, or drag one of its ends to make it start or end at another time. Texts showing at the same time are put in rows of their own.
- **Change it:** double-click it, on the picture or on its bar. Emptied, it's deleted.
- **Delete it:** click it to select it, then **Delete**.

A text's times are those of the result, as the timeline shows them: cutting or trimming a part doesn't move the texts, which stay at the same time. A text past the end of what's kept isn't saved, and one going past it is shortened.

## Drawing over the video

Everything the snip editor draws can go over the video: arrows, rectangles, the pens and the highlighter, numbered steps, texts, emoji and blurs (see [Snipping](04-snipping.md)).

- **Draw...** (**D**) opens the snip editor over the frame at the playhead, with its tools, colors and sizes, the same as for snips. Draw, then click **Done** (or close the window): what you drew goes over the video from the playhead, for three seconds. Crop, copy and save aren't there: the drawing belongs to the video.
- **When it shows:** each drawing is a purple bar in its own row, under the texts, named after what it has ("Arrow, Step"). Drag the bar to move it in time, or drag one of its ends to make it start or end at another time.
- **Place it:** drag it on the picture to move all of it. The one selected has a dashed yellow frame.
- **Change it:** double-click it, on the picture or on its bar: the snip editor opens over its first frame with what's drawn, to move, add, change or delete anything in it. Taking everything away deletes the drawing.
- **Delete it:** click it to select it, then **Delete**.

Drawings are under the texts. As texts, they keep their times in the result when parts are cut. A blur takes its color from the frame where its drawing starts, so it hides the same place for as long as it shows, even if the picture under it changes.

## Sound

Music, or a voice explaining what happens, goes in a row of its own at the bottom of the timeline, under the texts.

- **Add sound...** asks for a sound file (MP3, WAV, M4A, WMA, AAC or FLAC: what Windows plays) and puts it at the playhead, until the end of the file or of the video, the sooner. Each sound is a green bar with its file's name.
- **When it plays:** drag the bar to move it in time. Drag its end to make it stop sooner; drag its start to start later in the file, so a song's quiet first seconds go. Neither goes past the file's start or end.
- **Volume** sets how loud the sound selected is: 100%, 75%, 50%, 25% or Off. With no sound selected, it sets the video's own sound: turn it down under music, or off to take out a recording's noise. The button says whose volume it is.
- **Delete it:** click it to select it, then **Delete**.

As texts, sounds keep their times in the result: cutting a part doesn't move them. The sound file must still be there when you save.

## Saving

**Save as...** (**Ctrl+S**) asks where to save the parts kept, one after the other at their speeds, with the texts over them. It suggests the video's name with "(edited)" in its folder; choose **MP4 video** or **GIF animation** as the type. You can't save over the video you're editing.

- **MP4:** H.264, at the video's own size, made with the encoder built into Windows, which uses the graphics card when it can. The video's own sound is kept with its parts (but for parts at another speed), at its volume, with the sounds added over it.
- **GIF:** saved as an MP4 first, then made a GIF as a recording is, with `GifFramesPerSecond` and `GifMaxWidth` from [recording.cfg](04-snipping.md#recordingcfg). A GIF has no sound.

Saving takes a while for a long video: the toolbar shows how far it got, and **Cancel** (or **Esc**) stops it without leaving a file. The title bar shows `*` after the name while there are changes not saved; closing the window, or opening another video, then asks first.

---

← Previous: [Keyboard](21-keyboard.md) | [Contents](README.md)
