package ru.mortytv.home;

import android.app.Activity;
import android.content.*;
import android.content.pm.*;
import android.graphics.*;
import android.graphics.drawable.Drawable;
import android.net.Uri;
import android.os.*;
import android.provider.Settings;
import android.view.*;
import android.widget.Toast;
import java.util.*;
import java.io.*;

public class Home extends Activity {
    static final String VPN="net.stealthsurf.android";
    final String[] ids={"com.google.android.youtube.tv","com.vk.tv",VPN,"org.videolan.vlc","ru.kinopoisk.tv","com.android.vending"};
    final String[] titles={"YouTube","VK Видео","StealthSurf VPN","VLC","Кинопоиск","Play Маркет"};
    final String[] notes={"Видео, музыка и прямые эфиры","Видео и трансляции","Приватное подключение","Фильмы и музыка с устройства","Фильмы и сериалы","Приложения для телевизора"};
    final int[] accents={0xffff424f,0xff489bff,0xff3ce1cd,0xffffa048,0xffbc8fff,0xff77ebad};
    final HashMap<String,Drawable> icons=new HashMap<>();
    final HashMap<String,String> labels=new HashMap<>();
    final ArrayList<String> all=new ArrayList<>();
    Screen screen;
    SharedPreferences prefs;
    int tab=0,index=0,theme;
    boolean menu=false;
    long intro,changed;
    Bitmap morty;
    final BroadcastReceiver packages=new BroadcastReceiver(){
        @Override public void onReceive(Context context,Intent event){refresh();}
    };

    @Override public void onCreate(Bundle b){
        super.onCreate(b);
        prefs=getSharedPreferences("home",0);
        theme=prefs.getInt("theme",0)%3;
        try(InputStream in=getAssets().open("morty.png")){morty=BitmapFactory.decodeStream(in);}
        catch(IOException ignored){}
        screen=new Screen();
        setContentView(screen);
        IntentFilter changes=new IntentFilter(Intent.ACTION_PACKAGE_ADDED);
        changes.addAction(Intent.ACTION_PACKAGE_REMOVED);
        changes.addDataScheme("package");
        if(Build.VERSION.SDK_INT>=33)registerReceiver(packages,changes,RECEIVER_NOT_EXPORTED);
        else registerReceiver(packages,changes);
        splash();
    }
    @Override protected void onDestroy(){
        unregisterReceiver(packages);
        super.onDestroy();
    }
    void splash(){
        intro=SystemClock.uptimeMillis();
        screen.invalidate();
    }
    @Override protected void onNewIntent(Intent i){
        super.onNewIntent(i);
        if(i.getBooleanExtra("intro",false))splash();
        if(i.hasCategory(Intent.CATEGORY_HOME)){menu=false;tab=0;index=0;}
        screen.invalidate();
    }
    void refresh(){
        PackageManager pm=getPackageManager();
        icons.clear(); labels.clear(); all.clear();
        for(String c:new String[]{Intent.CATEGORY_LEANBACK_LAUNCHER,Intent.CATEGORY_LAUNCHER}){
            for(ResolveInfo r:pm.queryIntentActivities(new Intent(Intent.ACTION_MAIN).addCategory(c),0)){
                String id=r.activityInfo.packageName;
                if(id.equals(getPackageName())||icons.containsKey(id))continue;
                all.add(id); icons.put(id,r.loadIcon(pm)); labels.put(id,r.loadLabel(pm).toString());
            }
        }
        for(int i=0;i<ids.length;i++)labels.put(ids[i],titles[i]);
        if(tab==1&&all.isEmpty())tab=0;
        index=Math.min(index,count()-1);
        screen.invalidate();
    }
    @Override protected void onResume(){
        super.onResume();
        getWindow().getDecorView().setSystemUiVisibility(5894);
        refresh();
    }
    int count(){return tab==1?all.size():ids.length;}
    String item(int n){return tab==1?all.get(n):ids[n];}
    void launch(String id){
        PackageManager pm=getPackageManager();
        Intent i=pm.getLeanbackLaunchIntentForPackage(id);
        if(i==null)i=pm.getLaunchIntentForPackage(id);
        if(i==null&&VPN.equals(id)){
            Toast.makeText(this,"В Windows нажмите «Настроить стандартные приложения»",Toast.LENGTH_LONG).show();
            return;
        }
        if(i==null)i=new Intent(Intent.ACTION_VIEW,Uri.parse("market://details?id="+id)).setPackage("com.android.vending");
        open(i);
    }
    void open(Intent intent){
        try{startActivity(intent);}
        catch(Exception e){Toast.makeText(this,"Не удалось открыть приложение",Toast.LENGTH_SHORT).show();}
    }
    int nav=0;
    void select(){
        if(!menu)launch(item(index));
        else if(nav<2){tab=nav==1&&!all.isEmpty()?1:0;index=0;menu=false;}
        else if(nav==2){theme=(theme+1)%3;prefs.edit().putInt("theme",theme).apply();screen.space();}
        else if(nav==3)open(new Intent(Settings.ACTION_SETTINGS));
        else splash();
    }
    @Override public void onBackPressed(){intro=-5000;menu=false;tab=index=nav=0;screen.invalidate();}
    @Override public boolean onKeyDown(int k,KeyEvent e){
        if(k==4||k==97){onBackPressed();return true;}
        if(SystemClock.uptimeMillis()-intro<2300){intro=-5000;screen.invalidate();return true;}
        switch(k){
            case 19:if(!menu){nav=tab;menu=true;}break;
            case 20:menu=false;break;
            case 21:if(menu)nav=Math.max(0,nav-1);else index=Math.max(0,index-1);break;
            case 22:if(menu)nav=Math.min(4,nav+1);else index=Math.min(count()-1,index+1);break;
            case 23:case 66:case 96:if(e.getRepeatCount()==0)select();break;
            default:return super.onKeyDown(k,e);
        }
        changed=SystemClock.uptimeMillis();screen.invalidate();return true;
    }
    final int[] tabs={222,366,573,703,882,1046};
    int offset(){return Math.max(0,index-5);}
    class Screen extends View {
        Paint p=new Paint(3);
        Bitmap art;
        int[][] palettes={{0xff9473ff,0xff391e79},{0xff49e1ea,0xff0a556b},{0xffffa66f,0xff942849}};
        Screen(){super(Home.this);space();}
        void box(Canvas c,float x,float y,float w,float h,float r,int color){
            p.setColor(color);c.drawRoundRect(x,y,x+w,y+h,r,r,p);
        }
        void label(Canvas c,String s,float x,float y,float size,int color,boolean bold){
            p.setColor(color);p.setTextSize(size);p.setTypeface(bold?Typeface.DEFAULT_BOLD:Typeface.DEFAULT);
            c.drawText(s,x,y,p);
        }
        void space(){
            art=Bitmap.createBitmap(1280,720,Bitmap.Config.ARGB_8888);
            Canvas c=new Canvas(art);
            int a=palettes[theme][0],b=palettes[theme][1];
            c.drawColor(0xff080a14);
            p.setShader(new RadialGradient(958,318,622,b,0xff080a14,Shader.TileMode.CLAMP));
            c.drawPaint(p);p.setShader(null);
            Random r=new Random(811);
            for(int i=0;i<1550;i++){
                p.setColor(Color.argb(r.nextInt(175),238,245,255));
                c.drawCircle(r.nextInt(1280),r.nextInt(610),r.nextFloat()*1.25f,p);
            }
            c.save();c.translate(930,295);c.rotate(-19);
            p.setColor(Color.WHITE);
            p.setShader(new RadialGradient(0,0,292,new int[]{a,a,0x00000000},new float[]{0,.57f,1},Shader.TileMode.CLAMP));
            c.drawCircle(0,0,292,p);p.setShader(null);
            for(int pass=0;pass<2;pass++){
                p.setStyle(Paint.Style.STROKE);
                for(int i=0;i<114;i++){
                    p.setStrokeWidth(i%13==0?2:1);
                    p.setColor(i%4==0?a:0xfff0e7ff);p.setAlpha(i<8?155:r.nextInt(86));
                    if(i>75&&i<87)continue;
                    float x=237+i*1.65f;
                    c.drawArc(-x,-x*.18f,x,x*.18f,pass==0?180:0,180,false,p);
                }
                p.setStyle(Paint.Style.FILL);p.setColor(Color.WHITE);
                if(pass==0){
                    p.setShader(new RadialGradient(78,100,308,new int[]{0xff070819,0xff0b0c20,b,a,0xfff9f4ff},new float[]{0,.62f,.86f,.96f,1},Shader.TileMode.CLAMP));
                    c.drawCircle(0,0,182,p);p.setShader(null);
                }
            }
            c.restore();
            p.setShader(new LinearGradient(0,355,0,638,0x00080912,0xff080912,Shader.TileMode.CLAMP));
            c.drawRect(0,355,1280,720,p);p.setShader(null);
        }
        void intro(Canvas c,float t){
            c.drawColor(0xff080912);
            c.save();c.translate(640,307);
            float scale=Math.min(1,t*3.1f);
            c.scale(scale,scale);
            p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(6);p.setStrokeCap(Paint.Cap.ROUND);
            for(int i=0;i<3;i++){
                p.setColor(i==1?0xffa490ff:0xff69ffcf);
                c.drawArc(-164,-164,164,164,t*190+120*i,94,false,p);
            }
            p.setStyle(Paint.Style.FILL);
            Path clip=new Path();clip.addCircle(0,0,150,Path.Direction.CW);
            c.clipPath(clip);c.drawColor(0xffcaffed);
            c.rotate(7*(float)Math.sin(t*7));
            float y=-145+Math.max(0,1-t*2)*300+8*(float)Math.sin(t*8);
            if(morty!=null)c.drawBitmap(morty,null,new RectF(-150,y,150,y+685),p);
            c.restore();
            label(c,"Morty",526,565,59,Color.WHITE,true);label(c,"TV",687,565,59,0xff69ffcf,true);
            box(c,535,608,210*t/2.3f,4,2,0xff69ffcf);
            postInvalidateOnAnimation();
        }
        @Override protected void onDraw(Canvas c){
            c.scale(getWidth()/1280f,getHeight()/720f);
            long now=SystemClock.uptimeMillis();
            if(now-intro<2300){intro(c,(now-intro)/1000f);return;}
            c.drawBitmap(art,0,0,p);
            label(c,"Morty",58,71,32,Color.WHITE,true);label(c,"TV",146,71,32,0xff71f4cf,true);
            String[] names={"Главная","Приложения","Фон","Настройки","Заставка"};
            for(int i=0;i<5;i++){
                boolean focus=menu&&nav==i;
                if(focus)box(c,tabs[i],36,tabs[i+1]-tabs[i]-8,48,24,Color.WHITE);
                label(c,names[i],tabs[i]+19,68,21,focus?0xff121324:i==tab?Color.WHITE:0xffc4c6de,i==tab);
                if(i==tab&&!focus)box(c,tabs[i]+19,82,35,3,2,0xff71f4cf);
            }
            label(c,android.text.format.DateFormat.format("HH:mm",new Date()).toString(),1135,71,29,Color.WHITE,true);
            String id=item(index);
            int idx=Arrays.asList(ids).indexOf(id);
            boolean installed=icons.containsKey(id);
            label(c,tab==0?"ИЗБРАННОЕ":"БИБЛИОТЕКА",64,188,18,0xff78f4d0,true);
            String name=labels.get(id);
            float font=76;
            p.setTypeface(Typeface.DEFAULT_BOLD);p.setTextSize(font);
            font*=Math.min(1,640/Math.max(1,p.measureText(name)));
            label(c,name,60,277,font,Color.WHITE,true);
            label(c,idx<0?"Приложение Android TV":notes[idx],65,325,24,0xffc7c8dd,false);
            box(c,64,365,installed?192:265,58,29,menu?0xffa5abc1:0xffedfff9);
            label(c,installed?"▶   Открыть":VPN.equals(id)?"Настроить на ПК":"＋   Установить",94,403,22,0xff0d1222,true);
            label(c,tab==0?"Быстрый доступ":"Все приложения",63,496,24,Color.WHITE,true);
            label(c,(index+1)+"  /  "+count(),1143,495,19,0xffbcc2d9,false);
            for(int j=0;j<6&&j+offset()<count();j++){
                int n=j+offset(),x=64+194*j;
                String key=item(n);
                int pos=Arrays.asList(ids).indexOf(key);
                boolean f=!menu&&index==n;
                c.save();
                if(f){
                    float progress=Math.min(1,(now-changed)/155f);
                    float z=1+progress*.045f;c.scale(z,z,x+88,585);
                    if(progress<1)postInvalidateOnAnimation();
                    box(c,x-3,517,182,136,20,0xff8affdc);
                }
                int accent=pos<0?0xff9ca2bc:accents[pos];
                p.setShader(new LinearGradient(x,520,x+176,649,new int[]{Color.rgb(Color.red(accent)/4+18,Color.green(accent)/4+20,Color.blue(accent)/4+28),0xff171a29},null,Shader.TileMode.CLAMP));
                box(c,x,520,176,130,17,Color.WHITE);p.setShader(null);
                Drawable icon=icons.get(key);
                if(icon!=null){icon.setBounds(x+57,535,x+119,597);icon.draw(c);}
                else {box(c,x+63,543,50,45,13,accent);label(c,"+",x+77,576,34,Color.WHITE,true);}
                String title=labels.get(key);
                p.setTypeface(Typeface.DEFAULT_BOLD);p.setTextSize(18);
                float size=18*Math.min(1,156/Math.max(1,p.measureText(title)));
                p.setTextSize(size);label(c,title,x+88-p.measureText(title)/2,628,size,Color.WHITE,true);
                c.restore();
            }
            postInvalidateDelayed(10000);
        }
        @Override public boolean onTouchEvent(android.view.MotionEvent e){
            if(e.getAction()!=MotionEvent.ACTION_UP)return true;
            if(SystemClock.uptimeMillis()-intro<2300){intro=-5000;invalidate();return true;}
            float x=e.getX()*1280/getWidth(),y=e.getY()*720/getHeight();
            if(y<100){
                for(int i=0;i<5;i++)if(x>=tabs[i]&&x<tabs[i+1]){menu=true;nav=i;select();break;}
            }else if(y>=514&&y<=660&&x>=64&&x<1228){
                int n=offset()+(int)((x-64)/194);
                if(n<count()){index=n;menu=false;select();}
            }else if(y>=365&&y<423&&x>=64&&x<=330){menu=false;select();}
            invalidate();return true;
        }
    }
}
