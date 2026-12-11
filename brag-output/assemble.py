from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import subprocess,html
R=Path(__file__).resolve().parent
C=R/'composition'
A=R.parent/'Assets'
font=str(A/'Thaleah_PixelFont/Materials/ThaleahFat_TTF.ttf')
cuts=[
 ('arena-take.mp4',.5,4,''),
 ('Video/Intro Video.mp4',21,8,''),
 ('lab.mp4',1,7,''),
 ('world-take.mp4',0,7,'WHITE CAT'),
 ('arena-take.mp4',4.5,5,'BLACK CAT'),
 ('world-take.mp4',11,6,'OVERPOWERED'),
 ('Video/Intro Video.mp4',58,5,''),
 ('ruins-run.mp4',1,8,''),
 ('ruins-run.mp4',10,7,''),
 ('arena-take.mp4',17,4,''),
 ('duel.mp4',0,7,''),
 ('finalvideo.mov',1,7,'COSMIC MEOWS')]
assert sum(c[2] for c in cuts)==75
tags=[];t=0
for i,(src,start,d,title) in enumerate(cuts):
 s=R/src
 if not s.exists():s=A/src
 out=f'shot-{i:02}.mp4'
 cmd=['ffmpeg','-v','error','-y','-ss',str(start),'-i',str(s)]
 vf='fps=30,scale=1920:1080:flags=lanczos,setsar=1'
 if title:
  im=Image.new('RGBA',(1920,1080));dr=ImageDraw.Draw(im)
  last=i==len(cuts)-1
  f=ImageFont.truetype(font,196 if last else 75)
  pos=(960,525) if last else (115,900)
  dr.text(pos,title,font=f,anchor='mm' if last else 'lm',fill='#fff4de',stroke_width=6,stroke_fill='#18102e')
  im.save(C/f'label-{i}.png')
  cmd+=['-loop','1','-framerate','30','-i',str(C/f'label-{i}.png'),'-filter_complex',f'[0:v]{vf}[bg];[1:v]format=rgba,fade=t=in:st=0.2:d=0.7:alpha=1[fg];[bg][fg]overlay=0:0']
 else:cmd+=['-vf',vf]
 cmd+=['-an','-frames:v',str(d*30),'-c:v','libx264','-threads','4','-preset','veryfast','-crf','17','-pix_fmt','yuv420p',str(C/out)]
 subprocess.run(cmd,check=True)
 tags.append(f'<video id="s{i}" class="clip" src="{out}" data-start="{t}" data-duration="{d}" data-track-index="0" muted playsinline></video>')
 t+=d
(C/'index.html').write_text('<!doctype html><html><head><style>*{margin:0}video{position:absolute;inset:0;width:1920px;height:1080px}</style></head><body><div id="film" data-composition-id="film" data-width="1920" data-height="1080" data-duration="75" data-fps="30">'+''.join(tags)+'<audio id="music" class="clip" src="score.wav" data-start="0" data-duration="75" data-track-index="1"></audio></div><script>window.__timelines=window.__timelines||{};</script></body></html>')
(C/'shots.txt').write_text(''.join(f"file 'shot-{i:02}.mp4'\n" for i in range(len(cuts))))

