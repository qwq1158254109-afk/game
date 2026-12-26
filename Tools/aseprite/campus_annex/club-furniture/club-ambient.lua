
-- Local ambience for the club. Exterior/window pixels remain the light source;
-- warm diffuse light and floor highlight compression, with a deep back wall.
local p=app.pixelColor
local fs=app.fs
local s=app.open(app.params.source);assert(s and s.width==768 and s.height==512)
local original=Image(s.width,s.height,ColorMode.RGB)
original:drawSprite(s,1,Point(0,0))
for _,existing in ipairs(s.layers) do
 if existing.name=="07  Club ambience and window falloff" then error("Use the ungraded source") end
end
local layer=s:newLayer()
layer.name="07  Club ambience and window falloff"
layer.blendMode=BlendMode.MULTIPLY
local mask=Image(s.width,s.height,ColorMode.RGB)
local function unit(t) return math.max(0,math.min(1,t)) end
local function smooth(t) t=unit(t);return t*t*(3-2*t) end
for y=0,s.height-1 do for x=0,s.width-1 do
 local q=original:getPixel(x,y)
 if p.rgbaA(q)>0 then
  local r,g,b=p.rgbaR(q),p.rgbaG(q),p.rgbaB(q)
  local y709=.2126*r+.7152*g+.0722*b
  local depth=smooth((y-170)/238)
  local roomFloor=smooth((y-151)/36)*(1-smooth((y-423)/31))
  local glassEdge=x<62 or x>639
  local windowColor=glassEdge and y>60 and y<350 and (b>.80*r or g>.90*r)
  local doorFront=x>=141 and x<=278 and y>=387
  -- The wood floor darkens with distance from the window; retain the bright pane glass.
  local dim=.105+.033*depth+.017*smooth((x-400)/320)
  dim=dim + roomFloor*.15*smooth((y709-124)/69)
  -- Plaster at the back is darker below the picture rail than near the ceiling.
  local plaster=(not glassEdge and y>26 and y<165 and r>156 and g>126)
  if plaster then dim=dim+.040*smooth((y-55)/86)+.022 end
  if windowColor then dim=.045 end
  if doorFront then dim=math.min(dim,.085) end
  if y709<52 then dim=dim*.49 end
  -- Stabilize blocks on the pixel lattice, without blur or anti-aliased masks.
  dim=math.floor(dim*80+.5)/80
  mask:drawPixel(x,y,p.rgba(math.floor(255*(1-dim)+.5),math.floor(255*(1-dim*.98)+.5),math.floor(255*(1-dim*.90)+.5),255))
 end
end end
s:newCel(layer,1,mask,Point(0,0))
local native=Image(768,512,ColorMode.RGB)
native:drawSprite(s,1,Point(0,0))
local out=app.params.output
s:saveAs(fs.joinPath(out,"ClubRoom.aseprite"))
s:saveCopyAs(fs.joinPath(out,"ClubRoom-grid.png"))
local full=Sprite(1536,1024,ColorMode.RGB)
local img=Image(1536,1024,ColorMode.RGB)
for y=0,1023 do for x=0,1535 do img:drawPixel(x,y,native:getPixel(x//2,y//2)) end end
full.layers[1]:cel(1).image=img
full:saveCopyAs(fs.joinPath(out,"ClubRoom.png"));full:close();s:close()
