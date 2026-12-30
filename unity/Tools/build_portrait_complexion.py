"""Recover the existing browser head-only CC0 MakeHuman pigment.
No network downloads; guard.webp already belongs to this project, documented
in godot/assets/faces/README.md. Convert the decoded pixels losslessly to the
Unity Resources PNG; do not generate or reconstruct any missing body atlas.
Source credits: Data Collection AB, Joel Palmius and Jonas Hauquier, CC0
(September 2020); original guard diffuse SHA in the cited README.
"""
from pathlib import Path
import hashlib
from PIL import Image
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
SOURCE=ROOT/'godot/assets/faces/guard.webp'
EXPECTED='15621c715d629ff731f5626b6b3dda360b9429556c4de1c8d27ca4b361ab3e4c'
def build():
    assert hashlib.sha256(SOURCE.read_bytes()).hexdigest()==EXPECTED,'review changed CC0 head-only source'
    path=ROOT/'unity/Assets/Resources/Textures/portrait_campaign_complexion.png'
    with Image.open(SOURCE) as source:
        image=source.convert('RGB');assert image.size==(1024,1024);image.save(path,optimize=True)
    with Image.open(path) as check:assert check.size==(1024,1024) and check.mode=='RGB';check.verify()
    print('Campaign complexion: exact decoded 1024x1024 existing CC0 head-only atlas')
    # Fine surface grooves follow the project's own original scalp UV field,
    # leaving the existing cap and silhouette exact. The normal is periodic
    # across U like the original pigment, with much weaker along-strand slope.
    hair=ROOT/'unity/Assets/Resources/Textures/portrait_hair_detail_albedo.png'
    with Image.open(hair) as source:
        h=np.asarray(source.convert('L'),dtype=np.float32)/255
        assert h.shape==(512,512)
    dx=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*3.8
    pad=np.pad(h,((1,1),(0,0)),mode='edge');dy=(pad[2:]-pad[:-2])*1.9
    normal=np.stack((-dx,dy,np.ones_like(h)),axis=-1)
    normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    pixels=np.rint((normal*.5+.5)*255).astype(np.uint8)
    Image.fromarray(pixels).save(ROOT/'unity/Assets/Resources/Textures/portrait_campaign_hair_normal.png',optimize=True)
    print('Campaign hair: compact directional strand normal, original UV preserved')
if __name__=='__main__':build()
