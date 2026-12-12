// Dark, compact control styles (loaded at runtime with XamlReader - no build tooling needed).
namespace AyahWall
{
    static class Theme
    {
        public const string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <SolidColorBrush x:Key='Accent' Color='#D8B66A'/>
  <SolidColorBrush x:Key='Bg' Color='#0F1012'/>
  <SolidColorBrush x:Key='Panel' Color='#151619'/>
  <SolidColorBrush x:Key='Field' Color='#1C1D21'/>
  <SolidColorBrush x:Key='Line' Color='#26282D'/>
  <SolidColorBrush x:Key='Muted' Color='#8A8D93'/>
  <SolidColorBrush x:Key='Fg' Color='#ECE9E4'/>

  <Style TargetType='Button'>
    <Setter Property='Foreground' Value='#ECE9E4'/>
    <Setter Property='Background' Value='#1F2024'/>
    <Setter Property='BorderBrush' Value='#2A2C31'/>
    <Setter Property='Padding' Value='12,7'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Button'>
        <Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='8'>
          <Grid>
            <Border x:Name='hl' CornerRadius='7' Background='#16FFFFFF' Opacity='0'/>
            <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Grid>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='hl' Property='Opacity' Value='1'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.8'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.4'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>
  <Style x:Key='Primary' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'>
    <Setter Property='Background' Value='#D8B66A'/>
    <Setter Property='BorderBrush' Value='#D8B66A'/>
    <Setter Property='Foreground' Value='#17140E'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
  </Style>
  <Style x:Key='Ghost' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='BorderBrush' Value='Transparent'/>
    <Setter Property='Foreground' Value='#8A8D93'/>
    <Setter Property='Padding' Value='8,4'/>
  </Style>

  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='#ECE9E4'/>
    <Setter Property='CaretBrush' Value='#D8B66A'/>
    <Setter Property='SelectionBrush' Value='#D8B66A'/>
    <Setter Property='Padding' Value='10,7'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='TextBox'>
        <Border x:Name='b' Background='#1C1D21' BorderBrush='#26282D' BorderThickness='1' CornerRadius='8'>
          <ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' VerticalAlignment='Center'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#8C7646'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Switch' TargetType='CheckBox'>
    <Setter Property='Foreground' Value='#ECE9E4'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='CheckBox'>
        <Grid Background='Transparent' Margin='0,6'>
          <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
          <ContentPresenter VerticalAlignment='Center'/>
          <Border x:Name='track' Grid.Column='1' Width='36' Height='20' CornerRadius='10' Background='#2A2C31'>
            <Ellipse x:Name='knob' Width='14' Height='14' Margin='3,0' HorizontalAlignment='Left' Fill='#A5A8AE'/>
          </Border>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='track' Property='Background' Value='#D8B66A'/>
            <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
            <Setter TargetName='knob' Property='Fill' Value='#17140E'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Tick' TargetType='CheckBox'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='CheckBox'>
        <Border x:Name='box' Width='18' Height='18' CornerRadius='5' BorderThickness='1.5' BorderBrush='#3A3D44' Background='Transparent'>
          <Path x:Name='mark' Data='M3,8.5 L6.5,12 L13,4.5' Stroke='#17140E' StrokeThickness='2' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed' Margin='0.5,0,0,0'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='box' Property='Background' Value='#D8B66A'/>
            <Setter TargetName='box' Property='BorderBrush' Value='#D8B66A'/>
            <Setter TargetName='mark' Property='Visibility' Value='Visible'/>
          </Trigger>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#8C7646'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Seg' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='#8A8D93'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Border x:Name='b' CornerRadius='7' Padding='10,6' Background='Transparent'>
          <ContentPresenter HorizontalAlignment='Center'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='b' Property='Background' Value='#2A2C31'/>
            <Setter Property='Foreground' Value='#ECE9E4'/>
          </Trigger>
          <Trigger Property='IsMouseOver' Value='True'><Setter Property='Foreground' Value='#ECE9E4'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Chip' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='#A5A8AE'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Margin' Value='0,0,6,6'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Border x:Name='b' CornerRadius='12' Padding='10,3.5' BorderThickness='1' BorderBrush='#2A2C31' Background='Transparent'>
          <ContentPresenter/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='b' Property='Background' Value='#D8B66A'/>
            <Setter TargetName='b' Property='BorderBrush' Value='#D8B66A'/>
            <Setter Property='Foreground' Value='#17140E'/>
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Pos' TargetType='RadioButton'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Border Background='Transparent' Padding='3'>
          <Border x:Name='b' CornerRadius='4' Background='#26282D'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#3A3D44'/></Trigger>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#D8B66A'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='Swatch' TargetType='RadioButton'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Margin' Value='0,0,8,0'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RadioButton'>
        <Grid Width='26' Height='26' Background='Transparent'>
          <Ellipse x:Name='ring' Stroke='Transparent' StrokeThickness='2'/>
          <Ellipse Width='18' Height='18' Fill='{TemplateBinding Background}' Stroke='#33FFFFFF' StrokeThickness='1'/>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='ring' Property='Stroke' Value='#ECE9E4'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style x:Key='SliderFill' TargetType='RepeatButton'>
    <Setter Property='Focusable' Value='False'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RepeatButton'><Border Height='4' CornerRadius='2' Background='#D8B66A'/></ControlTemplate>
    </Setter.Value></Setter>
  </Style>
  <Style x:Key='SliderRest' TargetType='RepeatButton'>
    <Setter Property='Focusable' Value='False'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate>
    </Setter.Value></Setter>
  </Style>
  <Style TargetType='Slider'>
    <Setter Property='IsMoveToPointEnabled' Value='True'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='Slider'>
        <Grid Height='22' Background='Transparent'>
          <Border Height='4' CornerRadius='2' Background='#2A2C31' VerticalAlignment='Center'/>
          <Track x:Name='PART_Track'>
            <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource SliderFill}' Command='Slider.DecreaseLarge'/></Track.DecreaseRepeatButton>
            <Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource SliderRest}' Command='Slider.IncreaseLarge'/></Track.IncreaseRepeatButton>
            <Track.Thumb>
              <Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>
                <Ellipse x:Name='e' Width='14' Height='14' Fill='#ECE9E4'/>
                <ControlTemplate.Triggers><Trigger Property='IsDragging' Value='True'><Setter TargetName='e' Property='Fill' Value='#D8B66A'/></Trigger></ControlTemplate.Triggers>
              </ControlTemplate></Thumb.Template></Thumb>
            </Track.Thumb>
          </Track>
        </Grid>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='ComboBoxItem'>
    <Setter Property='Foreground' Value='#ECE9E4'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ComboBoxItem'>
        <Border x:Name='b' CornerRadius='6' Padding='10,6' Margin='4,1' Background='Transparent'>
          <ContentPresenter/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#2A2C31'/></Trigger>
          <Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='#D8B66A'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>
  <Style TargetType='ComboBox'>
    <Setter Property='Foreground' Value='#ECE9E4'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='ItemsPanel'><Setter.Value><ItemsPanelTemplate><VirtualizingStackPanel/></ItemsPanelTemplate></Setter.Value></Setter>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ComboBox'>
        <Grid>
          <ToggleButton Focusable='False' ClickMode='Press'
              IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
            <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'>
              <Border x:Name='b' Background='#1C1D21' BorderBrush='#26282D' BorderThickness='1' CornerRadius='8'/>
              <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#3A3D44'/></Trigger></ControlTemplate.Triggers>
            </ControlTemplate></ToggleButton.Template>
          </ToggleButton>
          <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                            Margin='11,7,30,7' IsHitTestVisible='False' VerticalAlignment='Center'/>
          <Path Data='M0,0 L4,4 L8,0' Stroke='#8A8D93' StrokeThickness='1.5' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0' IsHitTestVisible='False'/>
          <Popup IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
            <Border Background='#1C1D21' BorderBrush='#2E3036' BorderThickness='1' CornerRadius='9' Margin='0,4,0,0' Padding='0,4'
                    MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' MaxHeight='320'>
              <ScrollViewer CanContentScroll='True' HorizontalScrollBarVisibility='Disabled'><ItemsPresenter/></ScrollViewer>
            </Border>
          </Popup>
        </Grid>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>

  <Style TargetType='ScrollBar'>
    <Setter Property='MinWidth' Value='0'/>
    <Setter Property='Width' Value='8'/>
    <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ScrollBar'>
        <Track x:Name='PART_Track' IsDirectionReversed='True'>
          <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>
            <Border CornerRadius='3' Background='#2E3036' Margin='1,2'/>
          </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        </Track>
      </ControlTemplate>
    </Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
    }
}
