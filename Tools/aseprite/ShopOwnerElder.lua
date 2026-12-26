local sp=Sprite(64,64,ColorMode.RGB)
local img=sp.cels[1].image
local colors = {
 O=0x312933,D=0x494451,G=0x85838c,L=0xbab5b6,H=0xd8c9bd,
 S=0xa06156,T=0xd29174,U=0xf0bc91,E=0x59383b,
 V=0x6b3938,W=0x9b5144,X=0xbd6a53,
 C=0xb6a28f,I=0xe0c7a9,J=0xf4e2c3,
 B=0x373138,P=0x534a53,K=0x655959,N=0xa98655,R=0x82653f,F=0xcbab68
}
local function put(x,y,k)
 local n=colors[k]
 local c=app.pixelColor.rgba((n>>16)&255,(n>>8)&255,n&255,255)
 for dy=0,1 do for dx=0,1 do img:drawPixel(x*2+dx,y*2+dy,c) end end
end
local function line(x,y,s)
 for i=1,#s do local k=s:sub(i,i); if k~='.' then put(x+i-1,y,k) end end
end
-- Stocky feet and body, then hands and woven palm fan (all on a 2px grid).
line(9,30,'OOOOOO..OOOOOO')
line(9,29,'OPPBBO..OBPPBO')
line(9,28,'OKPBBO..OBBPBO')
line(9,27,'OKPPBBOOBBPBBO')
line(8,26,'OVVPBBBBBBBBVVO')
line(7,25,'OVVPPPBPPBBPVVVO')
line(6,24,'OSTOVVVCIIICVVVOSO')
line(5,23,'OSTUOVVXIJJICVVVOTSO')
line(5,22,'OIITOVXXIJJJICVVOTSO')
line(5,21,'OJJOOVXXIJJJICVVOCIO')
line(5,20,'OJIOWVXXIJJJICVWOCIO')
line(5,19,'OCJOXWXXIJJJICVWOCIO')
line(6,18,'OJJOXWWIJJJICVWOCIO')
line(6,17,'OIJXXWJIJJJICVWOCIO')
line(7,16,'OIJXJJIUUUJIWVJCO')
line(8,15,'OIJOCUUUTCIWJIO')
line(9,14,'OOCSTUUUTCOO')
-- Broad cheek, squinty eyes, and closely cropped grey hair.
line(9,13,'OSTTTGGGGTSSO')
line(8,12,'OSUTTUGGUTTTSSO')
line(8,11,'ODGUTUTTTTTSSSO')
line(7,10,'ODGTEETTETETSSSO')
line(7,9, 'ODGTTUUTTTUTSSDO')
line(7,8, 'ODGGUUTTTUTSDSDO')
line(8,7, 'ODGGUUUTTTUSDO')
line(8,6, 'ODGLHGUTTUGGDO')
line(8,5, 'ODGLLGHHGGDDOO')
line(8,4, 'ODGLHLGGLGGDO')
line(9,3, 'ODGHLGGGGDO')
line(10,2,'OOGLLGGOOO')
line(12,1,'OOOGGO')
-- Raised palm fan in front of shirt: hand and short stem first.
line(23,24,'OOTSO')
line(22,23,'OSUTSO')
line(22,22,'OSTNRO')
line(23,21,'ONRO')
line(24,20,'ONRO')
line(24,19,'ONRO')
line(23,18,'ORFRRO')
line(22,17,'ORCFNFRO')
line(22,16,'ORJFNJFRRO')
line(22,15,'ONFJNFJFRO')
line(22,14,'ONJJFJFJRO')
line(23,13,'ONJFJFNRO')
line(23,12,'ONJFFNRO')
line(24,11,'OONNRO')
sp.cels[1].layer.name="Elder - joined pixel clusters"
sp:saveAs(app.params['native'])
sp:saveCopyAs(app.params['png'])
