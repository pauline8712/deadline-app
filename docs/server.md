# En egen server (vecka 6, spår B)

## Övning 1: En server och en nyckel

**Krav:** Jag ska kunna styra servern från min dator, utan lösenord.

### Bevis före
Min publika nyckel låg inte på servern än, så jag blev nekad:
```
PS> ssh ubuntu@10.97.0.153
ubuntu@10.97.0.153: Permission denied (publickey).
```

### Vad jag gjorde
1. Skapade ett nyckelpar med `ssh-keygen -t ed25519`.
2. Lade den publika nyckeln i `~/.ssh/authorized_keys` på servern.
3. Jämförde serverns fingeravtryck med serverns eget innan jag svarade `yes`.
4. Loggade in med `ssh ubuntu@10.97.0.153`, utan lösenord.

### Bevis efter
Inloggad på servern:
```
ubuntu@starter-server:~$ whoami
ubuntu
ubuntu@starter-server:~$ hostname
starter-server
ubuntu@starter-server:~$ uname -m
x86_64
ubuntu@starter-server:~$ free -h
               total        used        free      shared  buff/cache   available
Mem:           3.8Gi       398Mi       3.3Gi       868Ki       317Mi       3.4Gi
Swap:             0B          0B          0B
ubuntu@starter-server:~$ df -h /
Filesystem      Size  Used Avail Use% Mounted on
/dev/sda1        19G  2.2G   17G  12% /
```

Försök med en annan nyckel nekas:
```
PS> ssh -i "$env:TEMP\fel_nyckel" -o IdentitiesOnly=yes ubuntu@10.97.0.153
ubuntu@10.97.0.153: Permission denied (publickey).
```

### Frågor
**Var finns min privata nyckel?**

SKRIV DITT SVAR HÄR

**Vad händer om jag tappar bort den?**

SKRIV DITT SVAR HÄR