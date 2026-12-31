package ru.mortytv.home;

import android.app.*;
import android.content.*;
import android.content.pm.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.net.Uri;
import android.os.Bundle;
import android.provider.Settings;
import android.view.*;
import android.widget.*;
import java.util.*;

public class Home extends Activity {
    final String[] ids={"com.google.android.youtube.tv","com.vk.tv","ru.kinopoisk.tv","org.videolan.vlc","com.android.vending"};
    final String[] titles={"YouTube","VK Видео","Кинопоиск","VLC","Play Маркет"};
    final int[] colors={0xffc91c39,0xff146ce3,0xff6329b7,0xffd25b12,0xff137966};
    LinearLayout page;
    HorizontalScrollView library;
    View first;
    TextView[] favorites=new TextView[5];
    Sky sky;
    float scale;
    SharedPreferences prefs;
    int px(int n){return Math.round(n*scale);}
    LinearLayout row(){
        LinearLayout l=new LinearLayout(this);
        l.setGravity(Gravity.CENTER_VERTICAL);
        return l;
    }
    TextView text(String s,int size){
        TextView t=new TextView(this);
        t.setText(s); t.setTextColor(Color.WHITE);
        t.setTextSize(0,px(size)); t.setGravity(Gravity.CENTER_VERTICAL);
        t.setTypeface(Typeface.create("sans-serif-medium",0));
        return t;
    }
    void style(View v,int color,boolean focused){
        GradientDrawable bg=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{color,color-0x00090909});
        bg.setCornerRadius(px(18));
        if(focused) bg.setStroke(px(4),Color.WHITE);
        v.setBackground(bg);
    }
    TextView tile(LinearLayout parent,String name,int width,int height,int color,View.OnClickListener action){
        TextView t=text(name,height>100?27:19);
        t.setGravity(Gravity.CENTER); t.setFocusable(true); t.setClickable(true);
        t.setOnClickListener(action); t.setMaxLines(2);
        t.setEllipsize(android.text.TextUtils.TruncateAt.END);
        t.setPadding(px(6),0,px(6),0);
        style(t,color,false);
        t.setOnFocusChangeListener((v,f)->{
            style(v,color,f);
            float z=f?1.055f:1;
            v.animate().scaleX(z).scaleY(z).setDuration(150).start();
            if(f)v.requestRectangleOnScreen(new Rect(-px(10),0,v.getWidth()+px(10),v.getHeight()),false);
        });
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(px(width),px(height));
        lp.setMargins(px(9),px(6),px(9),px(6));
        parent.addView(t,lp);
        return t;
    }
    void line(View v,int h){page.addView(v,-1,px(h));}
    @Override public void onCreate(Bundle state){
        super.onCreate(state);
        prefs=getSharedPreferences("home",0);
        scale=getResources().getDisplayMetrics().widthPixels/1280f;
        FrameLayout root=new FrameLayout(this);
        sky=new Sky(); root.addView(sky);
        page=row(); page.setOrientation(LinearLayout.VERTICAL); page.setGravity(Gravity.TOP);
        page.setPadding(px(55),px(32),px(55),0); root.addView(page);
        setContentView(root);
        LinearLayout top=row();
        top.addView(text(" Morty",34)); TextView tv=text("TV",34); tv.setTextColor(0xff83ffe0); top.addView(tv);
        top.addView(new View(this),new LinearLayout.LayoutParams(0,1,1));
        tile(top,"Сменить фон",168,48,0xff263550,v->{
            sky.theme=(sky.theme+1)%3;
            prefs.edit().putInt("theme",sky.theme).apply(); sky.invalidate();
        });
        tile(top,"Настройки",146,48,0xff263550,v->open(new Intent(Settings.ACTION_SETTINGS)));
        TextClock clock=new TextClock(this);
        clock.setFormat12Hour("HH:mm"); clock.setFormat24Hour("HH:mm");
        clock.setTextColor(Color.WHITE); clock.setTextSize(0,px(29)); clock.setPadding(px(18),0,px(8),0);
        top.addView(clock); line(top,66);
        line(new View(this),97);
        line(text("  Избранное",25),48);
        LinearLayout fav=row();
        for(int i=0;i<ids.length;i++){
            final String id=ids[i];
            TextView card=tile(fav,titles[i],216,124,colors[i],v->launch(id));
            favorites[i]=card;
            if(i==0)first=card;
        }
        line(fav,150);
        line(new View(this),18);
        line(text("  Все приложения",25),48);
        library=new HorizontalScrollView(this);
        library.setHorizontalScrollBarEnabled(false);
        library.setFocusable(false);
        line(library,137);
        TextView hint=text("  ←  →    Выбор          OK    Открыть          Домой    Вернуться в MortyTV",18);
        hint.setTextColor(0xffacb9ce); line(hint,68);
        first.requestFocusFromTouch();
    }
    void open(Intent intent){
        try{startActivity(intent);}
        catch(Exception e){Toast.makeText(this,"Не удалось открыть приложение",Toast.LENGTH_SHORT).show();}
    }
    void launch(String id){
        PackageManager pm=getPackageManager();
        Intent i=pm.getLeanbackLaunchIntentForPackage(id);
        if(i==null)i=pm.getLaunchIntentForPackage(id);
        if(i==null)i=new Intent(Intent.ACTION_VIEW,Uri.parse("market://details?id="+id)).setPackage("com.android.vending");
        open(i);
    }
    String lastList="";
    @Override protected void onResume(){
        super.onResume();
        getWindow().getDecorView().setSystemUiVisibility(5894);
        PackageManager pm=getPackageManager();
        Map<String,ResolveInfo> entries=new LinkedHashMap<>();
        for(String category:new String[]{Intent.CATEGORY_LEANBACK_LAUNCHER,Intent.CATEGORY_LAUNCHER}){
            for(ResolveInfo r:pm.queryIntentActivities(new Intent(Intent.ACTION_MAIN).addCategory(category),0)){
                String id=r.activityInfo.packageName;
                if(!id.equals(getPackageName()))entries.putIfAbsent(id,r);
            }
        }
        for(int i=0;i<ids.length;i++){
            boolean present=entries.containsKey(ids[i]);
            android.text.SpannableString label=new android.text.SpannableString(titles[i]+(present?"":"\nУстановить"));
            if(!present){
                label.setSpan(new android.text.style.RelativeSizeSpan(.62f),titles[i].length()+1,label.length(),0);
                label.setSpan(new android.text.style.ForegroundColorSpan(0xcfffffff),titles[i].length()+1,label.length(),0);
            }
            favorites[i].setText(label);
        }
        String list=entries.keySet().toString();
        if(list.equals(lastList))return;
        lastList=list;
        library.removeAllViews();
        LinearLayout apps=row();
        library.addView(apps);
        for(Map.Entry<String,ResolveInfo> entry:entries.entrySet()){
            ResolveInfo r=entry.getValue();
            String id=entry.getKey();
            TextView t=tile(apps,r.loadLabel(pm).toString(),176,98,0xff202c44,v->launch(id));
            Drawable icon=r.loadIcon(pm);
            icon.setBounds(0,0,px(40),px(40)); t.setCompoundDrawables(null,icon,null,null);
            t.setCompoundDrawablePadding(px(5));
            t.setPadding(px(6),px(12),px(6),px(6)); t.setSingleLine(true);
        }
    }
    @Override public void onBackPressed(){first.requestFocusFromTouch();}
    class Sky extends View {
        int theme=prefs.getInt("theme",0);
        final int[][] palette={{0xff0a1935,0xff426dab,0xffffa781},{0xff091d2b,0xff13747c,0xffa7ffcf},{0xff1a1034,0xff704a98,0xffff9bb6}};
        Sky(){super(Home.this);}
        @Override protected void onDraw(Canvas c){
            c.scale(scale,scale);
            Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
            int[] col=palette[theme];
            p.setShader(new LinearGradient(0,0,0,304,col,null,Shader.TileMode.CLAMP));
            c.drawRect(0,0,1280,720,p);
            p.setShader(null);
            Random rand=new Random(14);
            for(int i=0;i<140;i++){
                p.setColor(0x88ffffff);c.drawCircle(rand.nextInt(1280),rand.nextInt(174),rand.nextFloat()*1.5f,p);
            }
            p.setShader(new RadialGradient(876,179,210,0xaaffedbd,0x00ffce94,Shader.TileMode.CLAMP));
            c.drawCircle(876,179,210,p);p.setShader(null);
            p.setColor(0xfffff1cf);c.drawCircle(876,179,51,p);
            for(int layer=0;layer<4;layer++){
                Path path=new Path();path.moveTo(0,720);
                for(int x=0;x<=1296;x+=12){
                    double y=160+layer*39+Math.sin(x*.009+layer*3)*25+Math.cos(x*.023+layer)*13+rand.nextInt(10);
                    y+=68*Math.exp(-Math.pow((x-870)/165.,2));
                    path.lineTo(x,(float)y);
                }
                path.lineTo(1296,720);path.close();
                p.setColor(new int[]{0x99465583,0xdd293963,0xff142039,0xff0a1021}[layer]);
                c.drawPath(path,p);
            }
            p.setShader(new LinearGradient(0,125,0,420,0x00070c18,0xff070c18,Shader.TileMode.CLAMP));
            c.drawRect(0,125,1280,720,p);
        }
    }
}
