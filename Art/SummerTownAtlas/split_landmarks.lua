-- Rebuild with Aseprite 1.3: ASE_TOWN_DIR is an ASCII staging directory containing TownPainting.png.
-- The indexed production master is original art. Masks separate useful editable landmark/terrain regions;
-- partly occluded buildings do not acquire fictional unseen pixels. No state, hit target or captions in the plate.
local dir=os.getenv("ASE_TOWN_DIR"); assert(dir)
local function path(f) return app.fs.joinPath(dir,f) end
local src=app.open(path("TownPainting.png"));assert(src and src.width==608 and src.height==342)
app.command.ChangePixelFormat{format="rgb"}
local image=src.cels[1].image
local master=Sprite(608,342,ColorMode.RGB)
local definitions={
 {"Paper town | ground and canopies",nil},
 {"Water | parapet and bridge",{ {606,161},{604,341},{260,341},{260,333},{312,320},{354,304},{384,286},{430,272},{460,247},{478,232},{512,213},{544,218},{561,199},{590,182} }},
 {"Park | bench path and plane trees",{ {0,178},{32,169},{67,179},{94,179},{117,183},{144,176},{170,183},{191,190},{190,223},{182,265},{161,280},{100,288},{48,282},{0,267} }},
 {"Home | blue tiles and courtyard",{ {5,95},{40,73},{77,70},{77,66},{125,65},{135,84},{142,114},{146,156},{121,162},{78,163},{32,160},{4,158} }},
 {"School | clock field and front gate",{ {153,135},{165,111},{174,83},{175,38},{214,33},{260,32},{275,17},{285,9},{302,18},{307,33},{357,33},{391,34},{397,53},{389,61},{391,95},{407,119},{421,136},{419,162},{300,164},{280,161},{158,161} }},
 {"Old street | grey tile shopfronts",{ {418,66},{430,54},{466,52},{475,61},{510,59},{530,53},{560,50},{573,46},{607,50},{607,150},{552,146},{521,148},{516,157},{495,157},{491,148},{437,146},{424,141} }},
 {"Kiosk | striped awning counter and freezer",{ {212,197},{222,188},{237,186},{294,185},{299,191},{298,250},{280,258},{225,253},{211,252},{212,226},{208,218} } }
}
local function inpoly(x,y,poly)
 local yes=false;local j=#poly
 for i=1,#poly do
  local a,b=poly[i],poly[j]
  if (a[2]>y)~=(b[2]>y) and x<(b[1]-a[1])*(y-a[2])/(b[2]-a[2])+a[1] then yes=not yes end;j=i
 end
 return yes
end
local parts={}
for k,d in ipairs(definitions) do
 local layer=k==1 and master.layers[1] or master:newLayer();layer.name=d[1];local im=Image(master.spec)
 parts[k]={layer=layer,image=im}
 if d[2] then local lx,ly,rx,ry=608,342,0,0;for _,p in ipairs(d[2]) do lx=math.min(lx,p[1]);ly=math.min(ly,p[2]);rx=math.max(rx,p[1]);ry=math.max(ry,p[2]) end;parts[k].box={lx,ly,rx,ry} end
end
for y=0,341 do for x=0,607 do
 local dest=1;for k=#parts,2,-1 do local b=parts[k].box;if x>=b[1] and x<=b[3] and y>=b[2] and y<=b[4] and inpoly(x+.5,y+.5,definitions[k][2]) then dest=k;break end end
 parts[dest].image:drawPixel(x,y,image:getPixel(x,y))
end end
for k,p in ipairs(parts) do if k==1 then master.cels[1].image=p.image else master:newCel(p.layer,1,p.image) end end
-- An invisible guide layer in native asset coordinates, never part of an export.
local guide=master:newLayer();guide.name="Guide | landmark plaques & main road (hidden)"
local gi=Image(master.spec)
for _,r in ipairs({{12,66,135,100},{176,23,210,143},{422,57,180,103},{213,184,88,85}}) do
 local x,y,w,h=r[1],r[2],r[3],r[4];for xx=x,x+w-1 do gi:drawPixel(xx,y,Color{r=255,g=255,b=255});gi:drawPixel(xx,y+h-1,Color{r=255,g=255,b=255}) end
 for yy=y,y+h-1 do gi:drawPixel(x,yy,Color{r=255,g=255,b=255});gi:drawPixel(x+w-1,yy,Color{r=255,g=255,b=255}) end
end
for x=8,599 do gi:drawPixel(x,177,Color{r=194,g=61,b=40}) end
master:newCel(guide,1,gi);guide.isVisible=false;master:saveAs(path("TownAtlas.aseprite"))
master:saveCopyAs(path("TownGround.png"))
for _,r in ipairs({{"PostHome",14,60,133,103},{"PostSchool",171,12,232,152},{"PostStreet",425,47,182,108},{"PostKiosk",207,181,99,81}}) do
 local im=Image(image,Rectangle(r[2],r[3],r[4],r[5]));im:saveAs(path(r[1]..".png"))
end
local pin=Image(12,17,ColorMode.RGB)
local rows={"....oooo....","..ooaaaaoo..",".oaaaaaaaao.",".oaaahhaaao.","oaaahhhhaaao","oaaahwwhaaao","oaaahwwhaaao",".oaahhhhaaao",".oaaaaaaaao.","..oaaaaaao..","..ooaaaaoo..","...oaaaao...","....oaao....","....oaao....",".....oo.....",".....oo.....","............"}
local palette={o=Color{r=103,g=54,b=42},a=Color{r=193,g=74,b=54},h=Color{r=255,g=234,b=190},w=Color{r=255,g=250,b=220}}
for y,row in ipairs(rows) do for x=1,#row do local c=palette[row:sub(x,x)];if c then pin:drawPixel(x-1,y-1,c) end end end
pin:saveAs(path("InkPin.png"))
print("TOWN_MASTER_OK 608x342; 7 paint layers + 1 hidden guide; 4 postcards; 1 pin")