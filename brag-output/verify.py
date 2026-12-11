from pathlib import Path
import json,subprocess
R=Path(__file__).resolve().parent
def ff(*args):subprocess.run(['ffmpeg','-hide_banner','-v','error','-y',*map(str,args)],check=True)
src=R/'brag.mp4'
# Replace the first frame with the settled poster, preserving the 75-second timeline.
out=R/'verified-master.mp4'
ff('-i',src,'-i',R/'brag.jpg','-filter_complex',"[0:v][1:v]overlay=enable='eq(n,0)'[v]",'-map','[v]','-map','0:a','-t','75','-c:v','libx264','-threads','4','-preset','fast','-crf','16','-c:a','copy','-movflags','+faststart',out)
probe=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_streams','-show_format','-of','json',str(out)]))
v=next(x for x in probe['streams'] if x['codec_type']=='video')
a=next(x for x in probe['streams'] if x['codec_type']=='audio')
assert (v['width'],v['height'],v['r_frame_rate'],int(v['nb_frames']))==(1920,1080,'30/1',2250)
assert float(probe['format']['duration'])==75
ff('-xerror','-i',out,'-f','null','-')
out.replace(src)
(R/'verification.json').write_text(json.dumps(probe,indent=2))
ff('-i',src,'-vf','fps=1/4,scale=240:135,tile=5x4','-frames:v',1,R/'final-sheet.jpg')
