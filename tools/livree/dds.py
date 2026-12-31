# png -> dds DXT1 con tutte le mip, anche rettangolari
import io,glob,os,struct,sys
from PIL import Image
os.makedirs('dds',exist_ok=True)
for p in glob.glob('png/*.png'):
    im=Image.open(p).convert('RGB');w,h=im.size;d=b'';n=0
    while min(w,h)>=4:
        b=io.BytesIO();im.resize((w,h),Image.LANCZOS).save(b,'DDS',pixel_format='DXT1');b=b.getvalue()
        if n==0:H=bytearray(b[:128])
        d+=b[128:];n+=1;w//=2;h//=2
    struct.pack_into('<I',H,28,n);struct.pack_into('<I',H,8,struct.unpack_from('<I',H,8)[0]|0x20000);struct.pack_into('<I',H,108,0x401008)
    open('dds/'+os.path.basename(p)[:-4]+'.dds','wb').write(bytes(H)+d)
