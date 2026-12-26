-- ClubRoom facilities. One native pixel maps to 2x2 import pixels.
local rgba=app.pixelColor.rgba
local out=app.params.output
local function rgb(v) return rgba(v>>16,(v>>8)&255,v&255,255) end
local function draw(img,x,y,w,h,c)
  local p=rgb(c)
  for j=y,y+h-1 do for i=x,x+w-1 do img:drawPixel(i,j,p) end end
end
local function line(img,x,y,u,v,c)
  local n=math.max(math.abs(u-x),math.abs(v-y),1)
  for i=0,n do img:drawPixel(math.floor(x+(u-x)*i/n+.5),math.floor(y+(v-y)*i/n+.5),rgb(c)) end
end
local function make(w,h)
  return Image(w,h,ColorMode.RGB)
end
local function export(name,w,h,layers)
  local flat=Sprite(w,h,ColorMode.RGB)
  local native=Sprite(layers[1][2].width,layers[1][2].height,ColorMode.RGB)
  for i,v in ipairs(layers) do
    local label,img=v[1],v[2]
    local src=i==1 and native.layers[1] or native:newLayer();src.name=label
    if i==1 then src:cel(1).image=img else native:newCel(src,1,img,Point(0,0)) end
    local dst=i==1 and flat.layers[1] or flat:newLayer();dst.name=label
    local layer=make(w,h)
    for y=0,h-1 do
      for x=0,w-1 do
        layer:drawPixel(x,y,img:getPixel(x//2,y//2))
      end
    end
    if i==1 then dst:cel(1).image=layer else flat:newCel(dst,1,layer,Point(0,0)) end
  end
  native:saveAs(app.fs.joinPath(out,name..".aseprite"))
  flat:saveCopyAs(app.fs.joinPath(out,name..".png"))
  flat:close();native:close()
end


local srcDir=app.params.source
local wood,woodHi,front,oakDark,ink=0xae8055,0xd2a36f,0x986740,0x78523a,0x5a4536
local sage,sageHi,sageMid,sageDark=0x7c8067,0x959781,0x6f745b,0x565b48
local steel,steelHi,steelDark=0x77796c,0xaaa898,0x585c54
local clay,paper,cream,blue=0xb47159,0xd9c8a3,0xe7d8b9,0x7e9694
local function box(img, x, y, w, h, col, hi, lo)
  draw(img,x,y,w,h,lo);draw(img,x+1,y+1,w-2,h-2,col)
  draw(img,x+1,y+1,w-2,1,hi)
end
local function openArt(name)
  local f="ClubFinal_"..name
  local original=Image{fromFile=app.fs.joinPath(srcDir,f..".png")}
  assert(original.width>0)
  return f,original
end
local function drawNative(name,build)
  local f,img=openArt(name)
  local ow,oh=img.width,img.height
  local lx,ly,hx,hy=ow,oh,0,0
  for y=0,oh-1 do for x=0,ow-1 do
    if app.pixelColor.rgbaA(img:getPixel(x,y))>0 then
      lx=math.min(lx,x);ly=math.min(ly,y);hx=math.max(hx,x);hy=math.max(hy,y)
    end
  end end
  local a=make((ow+1)//2,(oh+1)//2)
  local b=make(a.width,a.height)
  local left,top=(lx+1)//2,(ly+1)//2
  local ww,hh=(hx+1)//2-left,(hy+1)//2-top
  local function X(x) return left+math.floor(x*ww/100+.5) end
  local function Y(y) return top+math.floor(y*hh/100+.5) end
  local function r(layer,x,y,w,h,c)
    local x0,y0=X(x),Y(y)
    draw(layer,x0,y0,math.max(1,X(x+w)-x0),math.max(1,Y(y+h)-y0),c)
  end
  local function k(layer,x,y,w,h,c,hi,lo)
    local x0,y0=X(x),Y(y);local w0,h0=X(x+w)-x0,Y(y+h)-y0
    if w0<=2 or h0<=2 then r(layer,x,y,w,h,c) else box(layer,x0,y0,w0,h0,c,hi,lo) end
  end
  local function l(layer,x,y,u,v,c) line(layer,X(x),Y(y),X(u),Y(v),c) end
  local function t(layer,x,y,w,h,inset,c)
    local y0,y1=Y(y),Y(y+h)
    for v=y0,y1-1 do
      local start=X(x+inset)-math.floor((X(x+inset)-X(x))*(v-y0)/math.max(1,y1-y0-1)+.0)
      local stop=X(x+w)-(start-X(x))
      draw(layer,start,v,stop-start,1,c)
    end
  end
  local function e(layer,x,y,w,h,c)
    local x0,y0,xx,yy=X(x),Y(y),X(x+w),Y(y+h);local rx,ry=(xx-x0)/2,(yy-y0)/2
    if rx<=0 or ry<=0 then return end
    for v=y0,yy-1 do
      local d=(v+.5-y0-ry)/ry
      local w0=rx*math.sqrt(math.max(0,1-d*d))
      local u=math.floor(x0+rx-w0+.3);local z=math.floor(x0+rx+w0-.3)
      if z>=u then draw(layer,u,v,z-u+1,1,c) end
    end
  end
  build(a,b,r,k,l,t,e)
  export(f,ow,oh,{{"01  Structure and contacts",a},{"02  Material details",b}})
end
drawNative("Sofa",function(a,b,r,k,l,t,e)
  k(a,8,78,84,15,front,wood,oakDark)
  for _,x in ipairs{2,92} do k(a,x,60,7,40,front,woodHi,oakDark) end
  k(a,10,0,80,61,sageMid,sageHi,sageDark)
  k(a,12,1,76,51,sage,sageHi,sageDark)
  r(a,49,5,2,43,sageDark);r(a,50.6,5,1,40,sageHi)
  t(a,8,47,84,33,4,sageDark);t(a,9,48,82,22,3,sageHi)
  t(a,10,50,80,19,2,sage);r(a,10,68,80,9,sageMid);r(a,11,67,78,2,0x92967b);r(a,12,75,76,2,0x626750)
  l(a,50,48,50,78,sageDark);l(b,12,62,47,62,0x878c6e);l(b,53,62,88,62,0x878c6e)
  k(a,0,29,12,32,front,wood,oakDark);k(a,88,29,12,32,front,wood,oakDark)
  r(a,1,31,8,20,wood);r(a,90,31,8,20,wood)
  l(b,14,20,45,20,0x90947b);l(b,55,20,86,20,0x90947b)
end)
drawNative("CoffeeTable",function(a,b,r,k,l,t,e)
  for _,x in ipairs{3,88} do k(a,x,67,10,33,front,woodHi,oakDark) end
  k(a,4,70,92,13,front,wood,oakDark)
  t(a,0,0,100,72,6,oakDark);t(a,1,1,98,61,6,wood)
  l(a,9,2,91,2,woodHi);t(a,1,28,98,1,4,front)
  t(a,1,45,98,1,2,front);r(a,2,60,96,2,woodHi)
  for _,p in ipairs{{15,14,20},{39,19,33},{84,23,6},{31,38,22},{62,51,25},{12,51,26}} do r(b,p[1],p[2],p[3],1,0xba8b5d) end
end)
drawNative("GreenRug",function(a,b,r,k,l,t,e)
  t(a,0,0,100,100,5,sageDark);t(a,1,2,98,95,5,0x8f8a6d)
  t(a,2,5,96,90,5,0x9b9477);t(a,4,10,92,80,4,0x817e63)
  t(a,5,12,90,76,4,0x989171)
  for _,y in ipairs{18,82} do
    r(b,12,y,76,1,0xa9a284)
    for x=13,85,6 do r(b,x,y+1,3,1,0x9d8c70) end
  end
  for _,x in ipairs{21,45,71} do r(b,x,31,12,1,0x9d977b);r(b,x+3,64,11,1,0x9d977b) end
end)
drawNative("LowCabinet",function(a,b,r,k,l,t,e)
  k(a,0,17,100,83,front,wood,oakDark)
  t(a,0,0,100,29,4,oakDark);t(a,1,1,98,25,3,wood); r(a,4,2,94,2,woodHi)
  r(a,3,27,93,3,woodHi);r(a,5,94,91,2,wood)
  for i=0,2 do
    k(a,5+i*30,34,29,59,wood,0xb78c60,oakDark)
    r(b,7+i*30,42,1,46,0xc09565)
    local handle=28+i*30
    r(b,handle,58,2,8,0xe1b679);r(b,handle+1,66,2,1,ink)
  end
  r(b,13,11,27,1,0xc69a68);r(b,53,19,25,1,0x997249)
end)
drawNative("MetalShelf",function(a,b,r,k,l,t,e)
  k(a,4,15,93,85,steelDark,steel,ink)
  r(a,9,21,78,74,0x646052)
  -- Projected shelf planes preserve the original box/book contact heights.
  for _,y in ipairs{0,27,52,75} do
    t(a,3,y,96,24,10,ink); t(a,5,y+1,92,21,10,steel)
    l(b,18,y+2,86,y+2,0x929286)
    r(a,4,y+20,91,3,steelHi); r(a,6,y+23,90,2,steelDark)
    r(b,21,y+18,57,1,0x939487)
  end
  for _,x in ipairs{1,90} do
    r(a,x,21,7,79,ink); r(a,x+1,21,4,78,steelHi)
    r(a,x+4,22,2,76,steel)
    for _,y in ipairs{27,50,74,96} do r(b,x+2,y,2,1,steelDark) end
  end
end)
drawNative("StandingFan",function(a,b,r,k,l,t,e)
  e(a,15,81,83,19,ink);e(a,18,80,78,18,steelDark);e(a,20,81,74,12,steel)
  r(a,46,42,18,49,steelDark);r(a,48,43,7,46,steelHi)
  k(a,61,17,39,22,blue,steelHi,steelDark)
  e(a,0,0,88,53,ink);e(a,2,1,83,51,steelHi);e(a,6,4,75,45,steelDark)
  e(a,11,7,64,38,0x85887b)
  l(b,19,13,65,37,0x5b6258); l(b,43,8,43,42,0x5d6259)
  l(b,18,39,69,12,0x606658);l(b,8,25,76,25,0x5e655b)
  e(b,32,16,23,16,0xb7b5a5)
  r(b,50,89,13,2,0x9a9c8b)
end)
drawNative("Whiteboard",function(a,b,r,k,l,t,e)
  k(a,0,0,100,91,steel,steelHi,ink)
  r(a,3,5,94,81,0xb9b8a7);r(a,4,5,92,79,0xe3dec9)
  r(a,4,77,92,7,0xd7d0b9)
  k(a,4,89,91,10,steel,steelHi,steelDark)
  r(b,13,86,14,4,0xe0c29e);r(b,14,86,10,2,paper)
  for i,v in ipairs{steelDark,clay,blue} do r(b,52+i*11,89,8,3,v) end
  for _,x in ipairs{2,96} do r(b,x,2,2,3,0xc2bba6) end
end)
drawNative("NoticeBoard",function(a,b,r,k,l,t,e)
  k(a,0,0,100,100,front,woodHi,ink)
  k(a,5,5,90,90,0xae8961,0xd0a774,oakDark)
  r(a,8,9,84,82,0xb79871)
  for _,p in ipairs{{17,22,22,42,paper},{48,18,31,36,cream},{52,60,28,15,0xc3ae85}} do
    r(b,p[1]+1,p[2]+2,p[3],p[4],0x977753)
    r(b,p[1],p[2],p[3],p[4],p[5])
    r(b,p[1]+3,p[2]+8,p[3]-7,2,0xbea882)
    r(b,p[1]+9,p[2],4,3,clay)
  end
  r(b,22,51,11,1,0xbdab85);r(b,53,32,22,1,0xc0ab86)
end)
drawNative("TrashCan",function(a,b,r,k,l,t,e)
  e(a,5,77,89,23,ink)
  r(a,7,20,87,69,steelDark);r(a,13,21,71,62,blue);r(a,15,24,10,55,0x9ea99d)
  r(a,69,26,11,59,0x607777)
  e(a,2,2,96,42,ink);e(a,5,0,90,39,steelHi);e(a,11,4,79,29,steelDark);e(a,16,8,68,24,0x434b45)
  r(b,22,69,8,7,0xa4b0a0)
end)
drawNative("CoatRack",function(a,b,r,k,l,t,e)
  e(a,0,87,100,13,ink);e(a,5,87,90,10,front);e(a,18,87,62,6,woodHi)
  k(a,38,4,24,86,wood,woodHi,oakDark)
  e(a,34,0,31,9,front);e(a,35,0,24,4,woodHi)
  for _,p in ipairs{{14,20,34,29},{82,17,54,27},{8,41,44,52},{88,40,57,50},{32,58,48,61},{78,55,58,62}} do
    l(a,p[1],p[2],p[3],p[4],ink);l(b,p[1],p[2]-1,p[3],p[4]-1,woodHi)
    e(b,p[1]-5,p[2]-4,12,6,front)
  end
  r(b,44,14,2,69,0xc49662)
end)
drawNative("TallPlant",function(a,b,r,k,l,t,e)
  e(a,10,90,83,10,oakDark)
  k(a,14,73,72,24,front,woodHi,oakDark);e(a,12,69,77,14,front);e(a,18,70,65,8,ink)
  r(a,43,20,5,56,sageDark);r(a,55,16,5,60,sageMid)
  for _,p in ipairs{{17,56,39,15},{47,52,45,14},{3,41,51,17},{49,35,50,17},{10,26,50,19},{53,22,45,18},{21,9,42,20},{51,3,37,20},{30,0,28,19}} do
    e(a,p[1],p[2]+2,p[3],p[4],sageDark);e(a,p[1],p[2],p[3],p[4]-2,p[2]%2==0 and 0x7d8567 or 0x71795c)
    l(b,p[1]+5,p[2]+4,p[1]+p[3]-8,p[2]+6,sageHi)
  end
  r(b,21,84,8,7,0xc69866)
end)

local colors={ink,oakDark,front,wood,woodHi,steelDark,steel,steelHi,
  sageDark,sageMid,sageHi,0x526a70,0x6d8787,0x94aaa0,0x8a594b,clay,0xce9a69,0xb7a07f,paper,cream}
for _,name in ipairs{"CabinetOrangeBooks","CabinetPurpleBox","CabinetSmallJar","CabinetSmallPlant","ShelfBlueBoxBottomA","ShelfBlueBoxBottomB","ShelfBlueBoxMiddle","ShelfBlueBoxTop","ShelfBooks","ShelfBrownBox","ShelfOrangeBoxBottom","ShelfOrangeBoxTop","ShelfTissues"} do
  local f,img=openArt(name)
  local a=make((img.width+1)//2,(img.height+1)//2)
  for y=0,a.height-1 do for x=0,a.width-1 do
    local count,rs,gs,bs=0,0,0,0
    for yy=y*2,math.min(img.height-1,y*2+1) do for xx=x*2,math.min(img.width-1,x*2+1) do
      local pix=img:getPixel(xx,yy)
      if app.pixelColor.rgbaA(pix)>128 then
        count=count+1;rs=rs+app.pixelColor.rgbaR(pix);gs=gs+app.pixelColor.rgbaG(pix);bs=bs+app.pixelColor.rgbaB(pix)
      end
    end end
    if count>1 then
      rs,gs,bs=rs/count+12,gs/count+8,bs/count+6
      local best,d0=colors[1],1e8
      for _,v in ipairs(colors) do
        local r,g,b=v>>16,(v>>8)&255,v&255
        local d=(rs-r)^2*.9+(gs-g)^2*1.25+(bs-b)^2*.9
        if d<d0 then best,d0=v,d end
      end
      a:drawPixel(x,y,rgb(best))
    end
  end end
  export(f,img.width,img.height,{{'01  Native campus palette and pixel blocks',a}})
end
