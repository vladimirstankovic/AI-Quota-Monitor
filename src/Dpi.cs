using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class AdaptiveForm:Form {
 [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
 protected float zoom=1;
 protected bool fixedPreview;
 protected static int Px(int n,float z){return (int)Math.Round(n*z);}
 protected static Rectangle Scaled(Rectangle r,float z){
  return Rectangle.FromLTRB(Px(r.Left,z),Px(r.Top,z),Px(r.Right,z),Px(r.Bottom,z));
 }
 protected static float Fit(Size size,Rectangle area,int dpi){
  return Math.Max(0.25f,Math.Min(dpi/96f,Math.Min((area.Width-24f)/size.Width,(area.Height-72f)/size.Height)));
 }
 protected static void Clamp(Form f,Rectangle a){
  f.Location=new Point(Math.Max(a.Left,Math.Min(f.Left,a.Right-f.Width)),Math.Max(a.Top,Math.Min(f.Top,a.Bottom-f.Height)));
 }
 protected static int WindowDpi(Form f){
  try{return (int)GetDpiForWindow(f.Handle);}catch(EntryPointNotFoundException){using(Graphics g=f.CreateGraphics())return (int)g.DpiX;}
 }
 class Metrics {
  public Control item;public Rectangle rect;public Font font;public Font owned;
 }
 Size original;
 List<Metrics> metrics=new List<Metrics>();
 int[] columns;
 protected override void OnLoad(EventArgs e){
  AutoScaleMode=AutoScaleMode.None;
  original=ClientSize;
  foreach(Control c in Controls){
   metrics.Add(new Metrics{item=c,rect=c.Bounds,font=c.Font});
   ListView list=c as ListView;
   if(list!=null){columns=new int[list.Columns.Count];for(int n=0;n<columns.Length;n++)columns[n]=list.Columns[n].Width;}
  }
  if(!fixedPreview)Adjust(WindowDpi(this));
  base.OnLoad(e);
 }
 protected virtual void Adjust(int dpi){
  Rectangle a=Screen.FromControl(this).WorkingArea;
  zoom=Fit(original,a,dpi);
  SuspendLayout();
  ClientSize=new Size(Px(original.Width,zoom),Px(original.Height,zoom));
  foreach(var m in metrics){
   Control c=m.item;
   var old=m.owned;
   m.owned=new Font(m.font.FontFamily,m.font.SizeInPoints*96f/72f*zoom,m.font.Style,GraphicsUnit.Pixel);
   c.Font=m.owned;if(old!=null)old.Dispose();
   c.Bounds=Scaled(m.rect,zoom);
   ListView list=c as ListView;
   if(list!=null)for(int n=0;n<columns.Length;n++)list.Columns[n].Width=Px(columns[n],zoom);
  }
  ResumeLayout(true);Clamp(this,a);Invalidate(true);
 }
 protected override void OnPaint(PaintEventArgs e){
  var previous=e.Graphics.Save();
  e.Graphics.ScaleTransform(zoom,zoom);base.OnPaint(e);e.Graphics.Restore(previous);
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x02E0 && !fixedPreview && original.Width>0){
   Rectangle bounds=Marshal.PtrToStructure<NativeBounds>(m.LParam).Rect;
   Location=bounds.Location;
   Adjust((int)(m.WParam.ToInt64()&65535));m.Result=IntPtr.Zero;return;
  }
  base.WndProc(ref m);
 }
 [StructLayout(LayoutKind.Sequential)]
 struct NativeBounds{public int l,t,r,b;public Rectangle Rect{get{return Rectangle.FromLTRB(l,t,r,b);}}}
 protected override void Dispose(bool disposing){
  if(disposing && metrics!=null)foreach(var m in metrics)if(m.owned!=null)m.owned.Dispose();
  base.Dispose(disposing);
 }
}
partial class Monitor5 {
 int renderDpi=96;
 Rectangle? testArea;
 Font buttonFace,pinFace;
 protected override void Adjust(int dpi){renderDpi=dpi;SwitchMode(small);}
 void ScaleDashboard(){
  Rectangle area=Screen.FromControl(this).WorkingArea;
  if(testArea.HasValue)area=new Rectangle(area.Location,new Size(Math.Min(area.Width,testArea.Value.Width),Math.Min(area.Height,testArea.Value.Height)));
  Size design=ClientSize;
  float factor=fixedPreview && testArea==null?1:Fit(design,area,renderDpi);
  // Windows can cap a top-level window below the requested size.
  Size requested=new Size(Px(design.Width,factor),Px(design.Height,factor));
  ClientSize=requested;
  if(ClientSize.Width<requested.Width || ClientSize.Height<requested.Height){
   factor=Math.Min(factor,Math.Min(ClientSize.Width/(float)design.Width,ClientSize.Height/(float)design.Height));
   ClientSize=new Size(Px(design.Width,factor),Px(design.Height,factor));
  }
  if(zoom!=factor || buttonFace==null){
   zoom=factor;
   var old=buttonFace;var oldPin=pinFace;
   buttonFace=new Font("Segoe UI",14*zoom,FontStyle.Bold,GraphicsUnit.Pixel);
   pinFace=new Font("Segoe MDL2 Assets",16*zoom,FontStyle.Regular,GraphicsUnit.Pixel);
   foreach(Control c in Controls)c.Font=c==pin?pinFace:buttonFace;
   if(old!=null)old.Dispose();if(oldPin!=null)oldPin.Dispose();
   foreach(Bitmap bmp in toolbarImages.Values)bmp.Dispose();
   toolbarImages.Clear();
   history.Image=ToolbarImage(Glyph.History);settings.Image=ToolbarImage(Glyph.Settings);leave.Image=ToolbarImage(Glyph.Exit);
   ToolbarIcons();
  }
  foreach(Control c in Controls)c.Bounds=Scaled(c.Bounds,zoom);

  Clamp(this,area);
 }
}
