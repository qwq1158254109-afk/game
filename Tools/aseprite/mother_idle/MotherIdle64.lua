-- 64 px, native Aseprite art. Run from this directory with aseprite -b --script MotherIdle64.lua.
-- Four independent shading ramps. No resized portrait or generated texture.
local art = Sprite(64,64,ColorMode.RGB)
local C=app.pixelColor
local colors={['#']=0x29192A,d=0x44232F,b=0x60313B,h=0x82423E,H=0xA95C4F,r=0xCE8064,g=0xF1AE84,
    t=0xAC5A53,s=0xD88871,p=0xF3B99D,P=0xF9CFB1,c=0xEF9684,W=0xFFF0D6,
    B=0x3B3B54,Z=0x545D7B,M=0x7B89A8,L=0xA2B5CF,l=0xC6D3E3,
    K=0x694F5B,V=0x92757B,A=0xB8A19D,T=0xD7BFB4,Y=0xF1D9BD}
local px = '#dbhHrgtspPcWBZMLlKVATY'
local pal=Palette(#px)
local rgba={}
local function pix(n) return C.rgba((n>>16)&255,(n>>8)&255,n&255,255) end
for i=1,#px do
  local token=px:sub(i,i)
  local n=colors[token]
  rgba[token]=pix(n)
  pal:setColor(i-1,Color{r=(n>>16)&255,g=(n>>8)&255,b=n&255,a=255})
end
art:setPalette(pal)
local img,idx=nil,0
local function layer(name)
  idx=idx+1
  local l=(idx==1 and art.layers[1]) or art:newLayer()
  l.name=string.format('%02d  %s',idx,name)
  local c=l:cel(1) or art:newCel(l,1,Image(64,64,ColorMode.RGB),Point(0,0))
  img=c.image
end
local function mark(y,x,s)
  for i=1,#s do
    local token=s:sub(i,i)
    if token~='.' and token~=' ' then
      assert(rgba[token],token)
      img:drawPixel(x+i-1,y,rgba[token])
    end
  end
end
local function band(y,a,b,fill) mark(y,a,fill:rep(b-a+1)) end
local function draw(y,rows)
  for i,r in ipairs(rows) do mark(y+i-1,r[1],r[2]) end
end
local function centered(y,rows)
  for i,r in ipairs(rows) do
    assert(#r%2==1,"odd width at "..(y+i-1)..": "..#r)
    mark(y+i-1,32-(#r//2),r)
  end
end
local function pair(y,list)
  -- Follow the same skeleton, not the same illumination.
  for i,q in ipairs(list) do
    local x,left,right=q[1],q[2],q[3]
    assert(#left==#right,"unequal sleeves: "..(y+i-1))
    mark(y+i-1,x,left)
    mark(y+i-1,(y>=52 and 66 or 65)-x-#right,right)
  end
end
layer("Chestnut bob / underpaint")
centered(1,{
  "ddddddd","ddddddddddddd","ddddhhhhhhbbddddd","dbbhhhhhhbbbbbbbbbd",
  "dbhhhhhhhbbbbbbbbbbbd","dbhhhhhhhbbbbbbbbbbbd",
  "dbhhhhhhbbbbbbbbbbbbbb#","dbhhhhhhbbbbbbbbbbbbbb#",
  "dhhhhhhhhbbbbbbbbbbbbbbb#","dhhhhhhhbbbbbbbbbbbbbbbb#",
  "dhhhhhbbbbbbbbbbbbbbbbbb#","dhhhhhbbbbbbbbbbbbbbbbbb#",
  "dhhhhhbbbbbbbbbbbbbbbbbbbb#","dhhhhhbbbbbbbbbbbbbbbbbbbb#",
  "dhhhhbbbbbbbbbbbbbbbbbbbbb#",
  "dHhhbbdddddddddddddddddbbhhb#","dHhhbbdddddddddddddddddbbhhb#",
  "dhhhbbdddddddddddddddddbbhhb#","dhhhbbddddddddddddddddbbhhhb#",
  "dbhhhbddddddddddddddddbbhhhb#","dbhhhbdddddddddddddddbbhhh#",
  "dbhhhbbddddddddddddbbhhb#","dbbhhbbddddddddddbbhbb#",
  "dbbhbbddddddddbhbb#","dbbbddddddddbb#","ddddd...ddddd"
})
layer("Legs / weight over the left foot")
pair(52,{
 {26,"#ttttd","dtttt#"},
 {26,"#tsssd","dssst#"},
 {26,"#sppsd","dspps#"},
 {26,"#pPPsd","dpPps#"},
 {26,"#pPPs#","#pPps#"},
 {27,"#PPs#","#pPs#"},
 {27,"#Pps#","#pps#"},
 {27,"#pps#","#pps#"}
})
layer("Flats / brown leather")
pair(57,{
 {26,"d....d","d....d"},
 {25,"#bpPpsd","dspppb#"},
 {25,"#httshd","dhtsth#"},
 {24,"#hrHhhbd","dbhHhhb#"},
 {24,"#bhhhbb#","#bhhhbb#"},
 {25,"######","######"}
})
layer("Skirt / single panel, shaded hem")
-- The hem is continuous. Soft light hits the front left fold; no slit.
centered(38,{
 "#VVVVVVVVVVVVV#",
 "#VVVVVVVVVVVVV#",
 "#VAAAAAAAAAAAV#",
 "#ATAAAAAAAAAAV#",
 "#ATAAAAAAAAAAAVV#",
 "#ATTTAAAAAAAAAVV#",
 "#ATTTAAAAATAAAVV#",
 "#ATYTAAAATAAAAAVVK#",
 "#ATYTAAAATTAAAAVVK#",
 "#ATTTAAAATTAAAAVVK#",
 "#AATTTAAVATTAAAAVAVK#",
 "#AATTTAAVATTAAAAVAVK#",
 "#AATTTAAVATTAAAAVAVK#",
 "#VAATTAAVATTTAAAVVAVVK#",
 "#KVAATAAVATTAAVVVVAVVK#",
 "dKKKKKKKKKKKKKKKKKKKd"
})
layer("Knit / soft rib waist")
centered(24,{
 "BB.....BB",
 "#LLMZ.....ZMMB#",
 "#lLLMZZZZZZMMMZZ#",
 "#lLLMMMMMMMMMMMZ#",
 "#LLMLLMMMMMMMMMZ#",
 "#LMLLLLMMMMMMMMZ#",
 "#LMLLMMMMMMMMMZZ#",
 "#MLMMMMMMMMMMZZB#",
 "#ZMMMMMMMMMMZZZB#",
 "BZMMMMMMMMMMZZZB#",
 "BZZZMMMMMMMZZZB",
 "BMMZZZZZZZZZZMB",
 "BMLMMZZZZZMMZZB",
 "#ZMLMMZMMMMMMZZB#",
 "#ZMMMMMMMMMZZZZB#",
 "#MMZMLMZMZMZMZZB#",
 "dBBBBBBBBBBBBBBBd"
})
layer("Knit / collar")
centered(22,{
 "#ttttt#",
 "#ttsst#",
 "#tsssp#",
 "ZspPpppsZ",
 "LZppPPpsMZZ",
 "ZMZpPpsZMZZ",
 "BZMMZZMZB",
 "BZZZZZB"
})

layer("Sleeves / hands folded")
pair(25,{
 {24,"#L","Z#"},
 {23,"#lL","MZ#"},
 {22,"#lLM","MMZ#"},
 {22,"#LLMZ","ZMMZ#"},
 {21,"#lLLMZ","ZMMZZ#"},
 {21,"#LLMZZ","BMMMZ#"},
 {21,"#LMMZB","BZMMZ#"},
 {21,"#LMMZB","BMMZZ#"},
 {21,"#LMMZB","BZMMZ#"},
 {21,"#LLMMZB","BMMMZZ#"},
 {21,"#LMLMMZB","BZMMMZZ#"},
 {22,"#LMMMLMB","BZMMLMZ#"},
 {22,"#ZMMMZMLB","BZMMMLMZ#"},
 {23,"#ZMMZZMB","BZMZMZZ#"},
 {24,"#BZZZB","BZZZB#"},
 {26,"#BB#","#BB#"}
})
layer("Hands / softly clasped")
draw(37,{
 {29,"BBB..BB"},
 {28,"dsttddtsd"},
 {28,"dpPPptspsd"},
 {28,"dspPPPPpsd"},
 {29,"dtsppssd"},
 {29,"dsPpstd"},
 {30,"dpsbd"},
 {31,"dd"}
})

layer("Face / cheeks")
centered(8,{
 ".....tps...",
 ".....tpPps...",
 ".....tpPPps....",
 "....tpPPPPps...",
 "..sspPPPPPPPs..",
 ".spPPPPPPPPPps.",
 "spPPPPPPPPPPpps",
 "#pPPPPPPPPPPPPps#",
 "#s#pPPPPPPPPPPPPps#s#",
 "#ptpPPPPPPPPPPPPpssp#",
 "#sstpPPPPPPPPPPPpsss#",
 "#s#pPPPPPPPPPPPp#s#",
 "#spPPPPPPPPPPPps#",
 "#tppPPPPPPPPpp#",
 "#tppPPPPPPps#",
 "#tppppst#",
 "#ttttt#"
})
layer("Face / expression")
mark(12,27,"bbb.....bbb")
mark(13,26,"h...........h")
mark(14,26,"d###.....###d")
mark(15,25,"dW#W#.....#W#Wd")
mark(16,26,"W#db.....bd#W")
mark(17,26,"Wbht.....thbW")
mark(18,32,"s")
mark(18,25,"cc...........cc")
mark(19,26,"c...........c")
mark(20,30,"t...t")
mark(21,31,"ttt")
mark(23,29,"tppppst")
layer("Hair / soft side part")
draw(1,{
 {29,"ddddddd"},
 {26,"dddHHhhhbddbd"},
 {24,"ddrrHHhhbbbdhhbbd"},
 {23,"drgrHHhhbhhhdhhhbdd"},
 {22,"drHHhhbHHhbbddbhhhhb#"},
 {22,"dHHhbhHHhbbdddbhhhhh#"},
 {21,"dhhbhHrHhbbdddbbhhhhhb#"},
 {21,"dhbhHrrHhbbdtpsbhhHHhb#"},
 {20,"dhbhHrHhbbbdtpPPsbhhHhhb#"},
 {20,"dhhhHHhbddbtpPPPPsbhhhhbb"},
 {20,"dhhHHhbbbdtpPPPPPPsbhhhb#"},
 {20,"dhhhhbddd"},
 {19,"dHhhbbd"},
 {19,"dhhhbd"},
 {19,"dhhbd"},
 {18,"dHhb"}
})
draw(12,{
 {39,"dbhhb#"},
 {39,"dbhbbbd"},
 {40,"dbhbb#"},
 {41,"dbhb#"}
})
mark(15,24,"#")
mark(16,41,"s#")
mark(17,24,"d")
mark(17,40,"d")
mark(18,24,"d")
mark(18,40,"d")
mark(19,20,"Hhb")
mark(20,21,"Hhb")
mark(21,22,"hhbd")
mark(22,23,"hhbd")
mark(23,24,"bbd")

art:saveAs("MotherIdle64.aseprite")
local out=Image(64,64,ColorMode.RGB)
out:drawSprite(art,1)
out:saveAs("MotherIdle64.png")
print("layers="..#art.layers.." palette="..#px)
