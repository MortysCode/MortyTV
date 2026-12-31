using SDL;
using static SDL.SDL3;

namespace MortyTV;

internal unsafe sealed class TvPad : IDisposable
{
    SDL_Gamepad* pad;
    long nextScan, nextRepeat;
    int previous;
    public string Name { get; private set; } = "";

    public TvPad()
    {
        SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS","1");
        if(!SDL_Init((SDL_InitFlags)0x2000)) throw new InvalidOperationException(SDL_GetError());
        SDL_SetGamepadEventsEnabled(false);
    }

    bool Button(int id) => SDL_GetGamepadButton(pad,(SDL_GamepadButton)id);
    int Read()
    {
        if(Button(0)) return 23; // A / Cross
        if(Button(1)) return 4;  // B / Circle
        if(Button(2)) return 85; // X / Square
        if(Button(3)||Button(4)) return 3; // Y / Triangle / View
        if(Button(6)) return 82;
        if(Button(9)) return 89;
        if(Button(10)) return 90;
        if(Button(11)) return 19;
        if(Button(12)) return 20;
        if(Button(13)) return 21;
        if(Button(14)) return 22;
        int x=SDL_GetGamepadAxis(pad,(SDL_GamepadAxis)0);
        int y=SDL_GetGamepadAxis(pad,(SDL_GamepadAxis)1);
        if(Math.Max(Math.Abs(x),Math.Abs(y))<16000)return 0;
        return Math.Abs(x)>Math.Abs(y)?(x<0?21:22):(y<0?19:20);
    }

    public int Poll()
    {
        SDL_PumpEvents();
        SDL_UpdateGamepads();
        SDL_FlushEvents(0,0xffff);
        long now=Environment.TickCount64;
        if(pad!=null&&!SDL_GamepadConnected(pad)) Close();
        if(pad==null && now>=nextScan)
        {
            nextScan=now+1000;
            int count=0;
            var ids=SDL_GetGamepads(&count);
            for(int i=0;i<count && pad==null;i++)pad=SDL_OpenGamepad(ids[i]);
            SDL_free(ids);
            if(pad!=null)Name=SDL_GetGamepadName(pad)??"Gamepad";
        }
        int key=pad==null?0:Read();
        if(key!=previous){previous=key;nextRepeat=now+420;return key;}
        if(key>=19&&key<=22&&now>=nextRepeat){nextRepeat=now+155;return key;}
        return 0;
    }
    void Close()
    {
        if(pad!=null)SDL_CloseGamepad(pad);
        pad=null;
        previous=0;
        Name="";
    }
    public void Dispose(){Close();SDL_Quit();}
}
