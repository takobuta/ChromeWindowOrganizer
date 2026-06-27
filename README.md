# ChromeWindowOrganizer

Windows上で起動している複数のGoogle Chromeウィンドウを検出し、
デスクトップ上に均等配置するためのツールです。

## 動作環境

- Windows
- .NET Framework 4.8
- Google Chrome

## 主な機能

- 表示中のChromeウィンドウを自動検出
- ウィンドウ数に応じた行数と列数の計算
- デスクトップ上への均等配置
- ウィンドウサイズを変更せず、左上座標のみを移動
- 最大化または最小化されたウィンドウを通常表示に復元

## ビルド方法

1. `ChromeWindowOrganizer.sln`をVisual Studioで開く
2. ビルド構成を`Release`に設定する
3. ソリューションをビルドする

## 実行方法

ビルド後、次の実行ファイルを起動します。

`ChromeWindowOrganizer.Console\bin\Release\ChromeWindowOrganizer.exe`

## 注意事項

- Chromeを管理者権限で起動している場合は、本ツールも管理者権限で実行してください。
- 本ツールはChromeのウィンドウサイズを変更しません。