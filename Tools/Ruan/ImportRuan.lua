-- Import the generated action sheet, keep complete pose bounds, and align feet.
local input=assert(app.open(app.params.input))
assert(input.width==1536 and input.height==1024)
local raw=Image(input.width,input.height,ColorMode.RGB)
raw:drawSprite(input,1)
local sprite=Sprite(320,320,ColorMode.RGB)
sprite.layers[1].name="Sprite_Ruan"
local bounds={
  {39,231,18,252,133},{290,477,32,252,388},{544,727,52,252,637},{802,982,43,252,899},{1054,1234,0,224,1157},{1303,1510,35,267,1414},
  {28,232,292,510,138},{275,483,290,510,387},{507,752,291,500,637},{805,1000,291,510,919},{1054,1235,292,510,1164},{1311,1494,287,510,1421},
  {33,222,528,763,130},{269,495,534,763,386},{518,757,537,763,625},{768,1014,543,763,894},{1035,1250,527,763,1148},{1302,1506,535,763,1403},
  {26,224,790,1019,124},{280,481,790,1019,384},{522,742,793,1019,625},{788,988,787,1019,887},{1056,1250,792,1019,1154},{1316,1512,799,1019,1418}
}
local times={.14,.14,.14,.14,.12,.12, .07,.07,.07,.07,.07,.07,
             .045,.05,.06,.05,.045,.07, .06,.075,.09,.12,.10,.12}
local pc=app.pixelColor
for i,b in ipairs(bounds) do
  if i>1 then sprite:newEmptyFrame() end
  local frame=Image(320,320,ColorMode.RGB)
  local baseline=(i==5 or i==6 or i==9) and 279 or 288
  for y=math.max(0,b[3]-3),math.min(raw.height-1,b[4]+3) do
    for x=math.max(0,b[1]-3),math.min(raw.width-1,b[2]+3) do
      local c=raw:getPixel(x,y)
      local alpha=pc.rgbaA(c)
      if alpha>64 then
        frame:drawPixel(x-b[5]+160,y-b[4]+baseline,
          pc.rgba(pc.rgbaR(c),pc.rgbaG(c),pc.rgbaB(c),math.min(255,math.floor((alpha-64)*255/177))))
      end
    end
  end
  sprite:newCel(sprite.layers[1],i,frame,Point(0,0))
  sprite.frames[i].duration=times[i]
end
for _,tag in ipairs({{"Idle",1,4},{"Jump",5,5},{"Fall",6,6},{"Run",7,12},{"Slash",13,18},{"DashSlash",19,22},{"Hurt",23,24}}) do
  sprite:newTag(tag[2],tag[3]).name=tag[1]
end
sprite:saveAs(app.params.output)
