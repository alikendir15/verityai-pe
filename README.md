# VerityAI

VerityAI, PocketMine-MP API 5.x için geliştirilmiş gelişmiş bir yapay zekâ NPC eklentisidir. Oyuncular ile etkileşim kurabilen, sohbet edebilen, belirli eşyaları verebilen, maden tespiti yapabilen, oyuncuyu takip edebilen ve çeşitli davranış senaryolarına sahip kapsamlı bir NPC sistemi sunar.

Bu proje, Java Edition için geliştirilen **Verity** modundan esinlenerek Minecraft Bedrock Edition (PocketMine-MP) platformuna uyarlanmıştır. Orijinal modun temel oynanış hissini ve etkileşim deneyimini PocketMine altyapısına uygun şekilde sunmayı amaçlamaktadır.

## Özellikler

* Yapay zekâ destekli NPC sistemi
* FormAPI tabanlı kullanıcı arayüzü
* Sohbet sistemi
* Eşya isteme sistemi
* Maden tespit sistemi
* Oyuncu takip sistemi
* Güven (Trust) sistemi
* Ruh hali sistemi
* Demon modu
* SQLite veritabanı desteği
* Yapılandırılabilir ayarlar
* Modüler ve optimize edilmiş mimari

## Gereksinimler

* PocketMine-MP API 5.x
* PHP 8.2 veya üzeri
* FormAPI

## Kurulum

1. Eklentiyi indirin.
2. `plugins/` klasörüne yerleştirin.
3. Sunucuyu yeniden başlatın.
4. `/verity spawn` komutu ile ilk NPC'yi oluşturun.

## Komutlar

### Oyuncu Komutları

| Komut            | Açıklama                                        |
| ---------------- | ----------------------------------------------- |
| `/verity`        | Ana menüyü açar                                 |
| `/verity chat`   | Sohbet ekranını açar                            |
| `/verity item`   | Eşya isteme ekranını açar                       |
| `/verity ore`    | Yakındaki madenleri tarar                       |
| `/verity follow` | Verity'nin sizi takip etmesini sağlar           |
| `/verity stay`   | Verity'nin bulunduğu konumda beklemesini sağlar |
| `/verity trust`  | Güven seviyesini gösterir                       |
| `/verity mood`   | Ruh halini görüntüler                           |
| `/verity info`   | Verity hakkında bilgi verir                     |

### Yönetici Komutları

| Komut            | Açıklama                                |
| ---------------- | --------------------------------------- |
| `/verity spawn`  | NPC oluşturur                           |
| `/verity remove` | NPC'yi kaldırır                         |
| `/verity tp`     | NPC'yi yanınıza ışınlar                 |
| `/verity demon`  | Demon modunu etkinleştirir              |
| `/verity normal` | Normal moda döndürür                    |
| `/verity reload` | Yapılandırma dosyalarını yeniden yükler |
| `/verity reset`  | Eklentiyi sıfırlar                      |
| `/verity debug`  | Hata ayıklama modunu açar               |

## Veritabanı

VerityAI, tüm oyuncu verilerini ve NPC bilgilerini SQLite veritabanında saklar.

## Performans

Eklenti, uzun süre çalışan sunucular için optimize edilmiş olup düşük bellek kullanımı ve yüksek performans hedeflenerek geliştirilmiştir.

## Lisans

Bu proje MIT Lisansı kapsamında yayımlanmaktadır.

## Not

Bu proje, Java Edition'daki **Verity** modundan esinlenerek Minecraft Bedrock Edition (PocketMine-MP) platformuna uyarlanmıştır. Orijinal modun birebir kopyası değildir; PocketMine altyapısının imkânları doğrultusunda benzer bir deneyim sunmayı amaçlamaktadır.

İyi eğlenceler.
