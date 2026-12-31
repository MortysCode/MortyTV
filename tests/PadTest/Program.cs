using SDL;
using static SDL.SDL3;
using MortyTV;
unsafe {
using var pad=new TvPad();
var desc=new SDL_VirtualJoystickDesc{version=(uint)sizeof(SDL_VirtualJoystickDesc),type=1,naxes=6,nbuttons=21,button_mask=0x1fffff,axis_mask=63};
var id=SDL_AttachVirtualJoystick(&desc);
var joy=SDL_OpenJoystick(id);
pad.Poll();
Console.WriteLine(pad.Name);
foreach(var (button,key) in new[]{(0,23),(1,4),(2,85),(3,3),(11,19),(12,20),(13,21),(14,22)}){
 SDL_SetJoystickVirtualButton(joy,button,true);
 int got=pad.Poll();
 if(got!=key)throw new Exception($"{button}: {got} vs {key}");
 SDL_SetJoystickVirtualButton(joy,button,false);pad.Poll();
}
SDL_SetJoystickVirtualAxis(joy,0,23456);
if(pad.Poll()!=22)throw new Exception("stick");
SDL_CloseJoystick(joy);SDL_DetachVirtualJoystick(id);
Console.WriteLine("PASS");
}
