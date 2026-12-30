"""第一步：把真车模型的贴图缩小成原始像素，给 build_real.py 用。用法 real_tex.py 临时目录"""
import os, sys, glob
from PIL import Image
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../data/Real/'); T = sys.argv[1]
for d in sys.argv[2:] or sorted(os.listdir(R)):
    os.makedirs(f'{T}/{d}', exist_ok=True)
    for f in glob.glob(f'{R}{d}/textures/*'):
        if 'normal' in f or 'Roughness' in f: continue
        im = Image.open(f).convert('RGBA'); w = min(1024, im.width); small = im.width <= 128; im = im if small else im.resize((w, w), Image.LANCZOS); im.save(f'{T}/{d}/{os.path.basename(f)}.png')
        open(f'{T}/{d}/{os.path.basename(f)}.raw', 'wb').write(im.width.to_bytes(4, 'little') + im.height.to_bytes(4, 'little') + im.tobytes())
