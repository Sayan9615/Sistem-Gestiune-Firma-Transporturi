# Proiect Aplicații Baze de Date — Sistem de gestiune pentru firme de transport

**Funcționalități de bază (date de profesoară):**
- Planificarea rutelor de transport
- Gestionarea flotei de vehicule
- Monitorizarea în timp real a vehiculelor cu GPS
- Generarea de rapoarte pentru consumul de combustibil

**Roluri:** Șofer, Dispecer, Manager

---

## 10 Funcționalități suplimentare (exemplificate pe roluri)

### 1. Autentificare, gestionarea conturilor și controlul accesului pe roluri (RBAC)
Fiecare utilizator are un cont cu rol și permisiuni salvate în baza de date, iar aplicația afișează meniuri/tab-uri diferite în funcție de rol.
- **Șofer:** Se autentifică, își vede profilul personal, datele permisului/atestatelor și își poate schimba parola.
- **Dispecer:** Vede lista șoferilor activi și statusul lor de disponibilitate (liber, în cursă, în concediu), fără drept de a șterge conturi.
- **Manager:** Creează, editează sau dezactivează conturi, atribuie roluri (Șofer/Dispecer/Manager) și vizualizează jurnalul de autentificări (audit log).

### 2. Gestionarea clienților și a comenzilor de transport
Administrarea firmelor cliente și a comenzilor de marfă (punct de încărcare, destinație, greutate, termen de livrare, status).
- **Șofer:** Vede doar comenzile care îi sunt alocate (adrese, persoană de contact, tip marfă) și actualizează statusul cursei (*Încărcat → În tranzit → Livrat*).
- **Dispecer:** Înregistrează clienți și comenzi noi, asociază comanda unui șofer și unui vehicul disponibil și urmărește statusul livrărilor.
- **Manager:** Vizualizează toate comenzile, filtrează după client/perioadă/status, poate anula comenzi și analizează volumul de comenzi pe clienți.

### 3. Gestionarea mentenanței, reviziilor și actelor vehiculelor (ITP, RCA, CASCO, Rovinietă)
Evidența intrărilor în service, a reparațiilor și a datelor de expirare pentru documentele legale, cu alerte automate.
- **Șofer:** Raportează defecțiuni tehnice apărute pe traseu (descriere, nivel de urgență) și verifică valabilitatea actelor mașinii alocate.
- **Dispecer:** Primește alerte când un act expiră sau apare o defecțiune și marchează vehiculul ca „Indisponibil / În service” pentru a nu-l aloca pe curse noi.
- **Manager:** Aprobă reparațiile, înregistrează costurile de service și asigurări și consultă istoricul de mentenanță și costul total per vehicul.

### 4. Gestionarea documentelor de transport (CMR, avize, dovadă de livrare – POD)
Evidența și arhivarea digitală a documentelor asociate fiecărei curse pentru trasabilitate și confirmarea livrării.
- **Șofer:** Încarcă dovada de livrare (POD / poză CMR semnat) și notează eventuale observații la predare (ex: marfă deteriorată sau lipsă).
- **Dispecer:** Generează și verifică documentele cursei înainte de plecare și validează confirmările încărcate de șoferi.
- **Manager:** Consultă arhiva de documente pe comenzi și clienți pentru audit, litigii sau facturare.

### 5. Evidența timpilor de conducere, odihnă și pontaj al șoferilor
Monitorizarea orelor conduse, a pauzelor obligatorii și a turelor de lucru (conform normelor de tahograf).
- **Șofer:** Înregistrează începutul/sfârșitul turei și pauzele de odihnă și vede câte ore mai are voie să conducă în ziua/săptămâna curentă.
- **Dispecer:** Verifică orele disponibile ale fiecărui șofer înainte de a-i atribui o cursă, evitând depășirea limitelor legale.
- **Manager:** Generează fișele lunare de pontaj pentru salarizare și primește alerte în cazul abaterilor de la programul de odihnă.

### 6. Raportarea și gestionarea incidentelor, accidentelor și amenzilor rutiere
Înregistrarea evenimentelor neprevăzute de pe traseu (accidente, pene, blocaje, amenzi) și urmărirea soluționării lor.
- **Șofer:** Declară incidentul sau amenda (dată, locație, descriere, cauză) direct din aplicație.
- **Dispecer:** Preia incidentul în timp real, coordonează intervenția (tractare, vehicul de schimb) și anunță clientul despre eventualele întârzieri.
- **Manager:** Urmărește dosarele de daună/asigurare, plata sau imputarea amenzilor și statisticile de incidente pe șoferi.

### 7. Gestionarea cheltuielilor de cursă și a deconturilor (diurne, taxe de drum, parcări)
Evidența tuturor costurilor adiționale ale unei curse, separat de consumul de combustibil.
- **Șofer:** Introduce cheltuielile făcute pe traseu (taxe de autostradă, poduri, parcări, diurne) împreună cu numărul bonului/chitanței.
- **Dispecer:** Verifică dacă cheltuielile corespund rutei și duratei cursei și le trimite mai departe spre aprobare.
- **Manager:** Aprobă sau respinge deconturile, calculează costul total al cursei și centralizează cheltuielile lunare.

### 8. Facturare și evidența încasărilor de la clienți
Emiterea facturilor pe baza comenzilor livrate și urmărirea plăților (*Achitat / Scadent / Restant*).
- **Șofer:** Nu are acces la acest modul (date financiare confidențiale).
- **Dispecer:** Marchează comenzile livrate ca „Gata de facturat” și vede un indicator dacă un client are restanțe (pentru a cere aprobare înainte de a accepta o comandă nouă).
- **Manager:** Emite facturi, înregistrează încasările, urmărește restanțele și analizează profitabilitatea (venituri vs. cheltuieli) pe cursă și pe client.

### 9. Sistem de notificări, alerte și mesagerie internă
Comunicare centralizată și istoric de notificări salvate în baza de date pentru coordonare rapidă între roluri.
- **Șofer:** Primește notificări la alocarea unei curse noi sau la modificarea unei adrese și poate trimite mesaje rapide dispecerului.
- **Dispecer:** Trimite instrucțiuni către un șofer sau către toți șoferii activi și primește alerte prioritare (întârzieri, incidente, mesaje noi).
- **Manager:** Trimite anunțuri generale către toată firma și primește alerte critice (accidente, expirări acte, depășiri buget).

### 10. Evaluarea performanței șoferilor și Dashboard managerial (KPI)
Calcularea indicatorilor de performanță pe baza datelor din baza de date (punctualitate, curse finalizate, incidente, grad de utilizare a flotei).
- **Șofer:** Vede propriul scor de performanță, procentul livrărilor la timp și istoricul curselor finalizate.
- **Dispecer:** Vede indicatorii operaționali zilnici (curse în desfășurare, curse întârziate, vehicule și șoferi liberi).
- **Manager:** Vizualizează tabloul de bord (KPI) pe perioade, compară performanța șoferilor și a vehiculelor și exportă rapoarte operaționale și financiare.
