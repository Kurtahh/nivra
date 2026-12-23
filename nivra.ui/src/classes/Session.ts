const STORAGE_KEY = "nivra-session";

export class Session {
    static #instance: Session; 
    private username: String
    private id: Number;
    private todaySteps: number;
   
   private constructor()  {
        this.username = ""
        this.id = 0;
        this.todaySteps = 0;
        this.restore();
   }

   // Loads the saved login after a page reload.
   private restore() {
        const saved = sessionStorage.getItem(STORAGE_KEY);
        if (!saved) {
            return;
        }

        try {
            const { username, id } = JSON.parse(saved);
            this.username = username ?? "";
            this.id = Number(id) || 0;
        } catch {
            sessionStorage.removeItem(STORAGE_KEY);
        }
   }
   
   
   public static get instance(): Session {
       if (!Session.#instance) {
           Session.#instance = new Session()
       }
       return Session.#instance;
   }

    public isLoggedIn(): boolean {
        return Number(this.id) > 0;
    }
   
    public getId(): Number {
        return this.id;
    }

    public getUsername(): String {
        return this.username;
    }
    
    public getTodaySteps(): number {
       return this.todaySteps;
    }
    
    public async login( username: String, id: Number) {
        
       this.username = username;
       this.id = id;
       sessionStorage.setItem(STORAGE_KEY, JSON.stringify({ username, id }));
       this.todaySteps = await this.fetchTodaySteps().then(num => {
           return num
       })
    }
    
    public async  fetchTodaySteps(): Promise<number> {

        var items;
        await fetch(`http://localhost:5207/api/User/TodaySteps/${Session.instance.id}`).then(
           res => res.json()
        ).then(
           json => {
               items = json
           }
        )
        
        if (items != null)
            return items           
        
        return 0;
    }
}