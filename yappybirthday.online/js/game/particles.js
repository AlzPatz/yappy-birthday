function particleManager(main, logic) {
        this.main = main;
        this.logic = logic;
}
 
particleManager.prototype.init = function(pixels2metres, grav) {
        this.max_num = 300;
        this.lifetime = 0.6;
        this.diameter = 2.0;
        this.gravity = grav;
        this.pixels2metres = pixels2metres;
        this.metres2pixels = 1.0 / this.pixels2metres;
        this.thrust_v = 50.0;
       
        this.probability = 1.0;
        this.num_frame = 10.0;
       
        this.pieces = [];
        for(var p = 0; p < this.max_num; p++) {
                        this.pieces[p] = new Object();
                        this.pieces[p].active = false;
        }
       
        this.depth_pieces = 0.8;
       
        this.r0 = 1.0;
        this.r1 = 0.6;
        this.g0 = 1.0;
        this.g1 = 0.0;
        this.b0 = 0.0;
        this.b1 = 0.0;
}
 
particleManager.prototype.genExhaust = function(firework) {
        for(var n = 0; n < this.num_frame; n++) {
                if(Math.random() < this.probability) {
                	for(var p = 0; p < this.max_num; p++) {
                        if(!this.pieces[p].active) {
                                this.pieces[p].active = true;
                                this.pieces[p].x = firework.x;
                                this.pieces[p].y = firework.y;
                                this.pieces[p].count = 0.0;
                                //Unit facing opposite direction of firework
                                var vnx = -firework.nx;
                                var vny = -firework.ny;
                                //Unit at 90 degrees, local horizontal axis
                                var hnx = -vny;
                                var hny = vnx;
                                //Number between -1 and 1 to represent eventual angle
                                var dir_rep = (Math.random() * 2.0) -1.0;
                                var intensity = Math.abs(dir_rep); //0 - 1 to help with variable lifetime
                               
                                var nx = (dir_rep * hnx) + vnx;
                                var ny = (dir_rep * hny) + vny;
                                var len = Math.sqrt((nx * nx ) + (ny * ny));
                                nx /= len;
                                ny /= len;
                               
                                this.pieces[p].vx = nx * this.thrust_v;
                                this.pieces[p].vy = ny * this.thrust_v;
                               
                                //Longest life directly behind rocket
                                this.pieces[p].lifetime = (1.0 - intensity) * this.lifetime;
                                                               
                                //Yellow Middle, Red Edges                
                                this.pieces[p].r = 1.0;
                                this.pieces[p].g = 1.0 - intensity;
                                this.pieces[p].b = 0.0;
                               
                                p = this.max_num; //short cut drop
                        }
                }
            }
        }
}
 
particleManager.prototype.genExploDust = function(firework, num, min_v, max_v) {
        for(var e = 0; e < this.num; e++){
                for(var p = 0; p < this.max_num; p++) {
                        if(!this.pieces[p].active) {
                                this.pieces[p].active = true;
                                this.pieces[p].x = firework.x;
                                this.pieces[p].y = firework.y;
                                this.pieces[p].count = 0.0;
                                var nx = (Math.random() * 2.0) -1.0;
                                var ny = (Math.random() * 2.0) - 1.0;
                                var len = Math.sqrt((nx * nx) + (ny * ny));
                                nx /= len;
                                ny /= len;
                                var speed = min_v + (Math.random() * (max_v - min_v));
                                this.pieces[p].vx = nx * speed;
                                this.pieces[p].vy = ny * speed;
                                this.pieces[p].vr = ((2.0 * Math.randon()) - 1.0) * max_rot;
                                this.pieces[p].r = this.r0 + (Math.random() * (this.r1 - this.r0));
                                this.pieces[p].g = this.g0 + (Math.random() * (this.g1 - this.g0));
                                this.pieces[p].b = this.b0 + (Math.random() * (this.b1 - this.b0));
                                this.pieces[p].angle = 0.0;
                                this.pieces[p].lifetime = this.lifetime;
                                p = this.max_num; //short cut drop
                        }
                }
        }
}
 
particleManager.prototype.update = function() {
        for(var p = 0; p < this.max_num; p++) {
                if(this.pieces[p].active) {
                        var x = this.pieces[p].x * this.pixels2metres;
                        var y = this.pieces[p].y * this.pixels2metres;
                        this.pieces[p].vy += frameTimer.seconds * this.gravity;
                        x += this.pieces[p].vx * frameTimer.seconds;
                        y += this.pieces[p].vy * frameTimer.seconds;
                        this.pieces[p].x = x * this.metres2pixels;
                        this.pieces[p].y = y * this.metres2pixels;
                        if(this.pieces[p].y < -100.0) {
                            this.pieces[p].active = false;
                        }
                        this.pieces[p].count += frameTimer.seconds;
                        if(this.pieces[p].count > this.pieces[p].lifetime) {
                                        this.pieces[p].count = this.pieces[p].lifetime;
                                        this.pieces[p].active = false;
                        }
                        var frac = this.pieces[p].count / this.pieces[p].lifetime;
                        var opacity = 1.0 - frac;
                        graphics.requestDraw(false,
                                         false,
                                         "bg_particle",
                                         this.pieces[p].x,
                                         this.pieces[p].y,
                                         this.diameter,
                                         this.diameter,
                                         0.0,
                                         this.depth_pieces,
                                         opacity * this.pieces[p].r, opacity * this.pieces[p].g, opacity * this.pieces[p].b,opacity,
                                         0.0,
                                         0.0,
                                         1.0,
                                         1.0);
                }
        }
}
