from PIL import Image;import json,sys
M=sys.argv[2:] or list(json.load(open('mezzi.json')));W=Image.new('RGB',(4*480,len(M)*300))
for r,v in enumerate(M):
    for c,k in enumerate(('sx','dx','fr','di')): W.paste(Image.open(f'viste/{v}_{k}.png').convert('RGB').resize((480,300)),(c*480,r*300))
W.save(sys.argv[1])
