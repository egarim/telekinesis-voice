import sys
from Xlib import X, display, Xatom
from PIL import Image
d=display.Display(); s=d.screen(); r=s.root; im=Image.open(sys.argv[1]).convert('RGB').resize((s.width_in_pixels,s.height_in_pixels))
p=r.create_pixmap(im.width,im.height,s.root_depth); gc=p.create_gc()
raw=im.tobytes('raw','BGRX'); row=im.width*4
for y in range(0,im.height,30):
    h=min(30,im.height-y); p.put_image(gc,0,y,im.width,h,X.ZPixmap,s.root_depth,0,raw[y*row:(y+h)*row])
for n in ('_XROOTPMAP_ID','ESETROOT_PMAP_ID'): r.change_property(d.intern_atom(n),Xatom.PIXMAP,32,[p.id])
r.change_attributes(background_pixmap=p); r.clear_area(); d.set_close_down_mode(X.RetainPermanent); d.sync()
