"""Compare both coupe revisions against the six view crops of the supplied model sheet."""
import argparse
from dataclasses import dataclass
from pathlib import Path
import subprocess
import tempfile

ROOT=Path(__file__).resolve().parents[3]
SHEET=ROOT/"References/Images/Models/ModernRallyCoupe/ModelReference.png"
FONT="/System/Library/Fonts/Supplemental/Arial.ttf"
WIDTH,HEIGHT=960,600
PIXELS_PER_METRE=180
GROUND=HEIGHT*.5+.93*PIXELS_PER_METRE

@dataclass(frozen=True)
class View:
    crop: tuple
    origin: tuple
    span_px: float
    span_m: float
    horizontal: bool = False
    plan: bool = False

# Anchors are estimated wheel centres and contact ground on the pixel sheet.
# Front and rear use track; side, top and bottom use the same 2.60 m wheelbase.
VIEWS={
    "Left": View((780,255,385,157),(980.5,409.0),235.0,2.60,True),
    "Right": View((1236,255,383,157),(1417.0,410.0),238.5,2.60,True),
    "Front": View((872,31,234,183),(990.5,212.5),192.0,1.77),
    "Rear": View((1295,30,235,184),(1413.0,213.5),194.0,1.77),
    "Top": View((791,461,362,160),(976.0,541.0),216.0,2.60,True,True),
    "Underside": View((1245,460,356,163),(1423.0,541.5),210.5,2.60,True,True),
}
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument("before",type=Path)
parser.add_argument("refined",type=Path)
parser.add_argument("output",type=Path)
args=parser.parse_args()
args.output.mkdir(parents=True,exist_ok=True)

def magick(*command):
    subprocess.run(["magick",*map(str,command)],check=True)

def lines(start,step,length,vertical):
    count=int(start//step)+1
    lines=[]
    for i in range(-count,int((length-start)/step)+1):
        at=round(start+i*step,1)
        if 0 <= at <= length:
            lines.append(f"line {at},0 {at},{HEIGHT}" if vertical else f"line 0,{at} {WIDTH},{at}")
    return " ".join(lines)

def labeled(src,target,title,view,reference=False):
    y=HEIGHT*.5 if view.plan else GROUND
    step=PIXELS_PER_METRE/10
    axle=(1.30 if view.horizontal else .885)*PIXELS_PER_METRE
    grid=lines(WIDTH*.5,step,WIDTH,True)+" "+lines(y,step,HEIGHT,False)
    primary=(f"line {WIDTH*.5-axle},0 {WIDTH*.5-axle},{HEIGHT} "
             f"line {WIDTH*.5+axle},0 {WIDTH*.5+axle},{HEIGHT} "
             f"line 0,{y} {WIDTH},{y}")
    if view.plan:
        for py in (y-.885*PIXELS_PER_METRE,y+.885*PIXELS_PER_METRE):
            primary+=f" line 0,{py} {WIDTH},{py}"
    with tempfile.TemporaryDirectory() as tmp:
        panel=Path(tmp)/"panel.png"
        if reference:
            x0,y0,w,h=view.crop
            ratio=PIXELS_PER_METRE*view.span_m/view.span_px
            x=round(WIDTH*.5-(view.origin[0]-x0)*ratio)
            top=round(y-(view.origin[1]-y0)*ratio)
            crop=Path(tmp)/"crop.png"
            magick(src,"-crop",f"{w}x{h}+{x0}+{y0}","+repage","-resize",f"{ratio*100:.6f}%",crop)
            magick("-size",f"{WIDTH}x{HEIGHT}","xc:#232a37",crop,"-geometry",f"{x:+d}{top:+d}",
                   "-compose","over","-composite",panel)
        else:
            magick("-size",f"{WIDTH}x{HEIGHT}","xc:#232a37",src,"-compose","over","-composite",panel)
        magick(panel,"-stroke","rgba(221,239,255,0.21)","-strokewidth","1","-draw",grid,
               "-stroke","rgba(99,227,222,0.67)","-strokewidth","1.6","-draw",primary,
               "-background","#18202c","-gravity","north","-splice","0x37",
               "-gravity","northwest","-font",FONT,"-pointsize","18","-stroke","none","-fill","#E4EDF7",
               "-annotate","+16+9",title,target)

overview=[]
with tempfile.TemporaryDirectory() as tmp:
    temp=Path(tmp)
    for name,view in VIEWS.items():
        paths=[temp/f"{name}_{label}.png" for label in ("reference","before","refined")]
        labeled(SHEET,paths[0],f"{name.upper()}  |  REFERENCE",view,True)
        labeled(args.before/f"{name}.png",paths[1],"EARLIER MODEL",view)
        labeled(args.refined/f"{name}.png",paths[2],"REFINED MODEL  |  GRID 0.10 m",view)
        output=args.output/f"{name}_Grid.png"
        magick(*paths,"+append",output)
        reduced=temp/f"{name}_Small.png"
        magick(output,"-resize","1740x",reduced)
        overview.append(reduced)
    magick(*overview,"-append",args.output/"Grid_Overview.png")
