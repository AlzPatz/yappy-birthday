function explosionManager(main, logic, particleManager) {
        this.main = main;
        this.logic = logic;
        this.particle = particleManager;
       
        this.num_per_explo = 30;
        this.max_num = 300;
        this.lifetime = 0.8;
       
        this.pieces = [];
        for(var p = 0; p < this.max_num; p++) {
                        this.pieces[p] = new Object();
                        this.pieces[p].active = false;
        }
       
        this.depth_pieces = 0.79;
       
        this.r0 = 1.0;
        this.r1 = 0.6;
        this.g0 = 1.0;
        this.g1 = 0.0;
        this.b0 = 0.0;
        this.b1 = 0.0;

        this.tex_face = "star-large";
        this.tex_none = "star-small";
}
 
explosionManager.prototype.init = function(isFace, pixels2metres, grav, num_dust_explo, dimension) {
    this.dimension = dimension;
    this.isFace = isFace;
    this.pixels2metres = pixels2metres;
    this.metres2pixels = 1.0 / this.pixels2metres;
    this.gravity = grav;
    this.num_dust = num_dust_explo;
}
 
explosionManager.prototype.trigger = function(firework, min_v, max_v, max_rot) {
    if(Math.random() > 0.5) {
        if(this.isFace) {
            sound.play("firework_pop_1");
        }
        else {
            sound.play("firework_pop_1_quiet");
        }
    }
    else {
        if(this.isFace) {
            sound.play("firework_pop_2");
        }
        else {
            sound.play("firework_pop_2_quiet");
        }
    }
    for(var e = 0; e < this.num_per_explo; e++){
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
                            this.pieces[p].vr = ((2.0 * Math.random()) - 1.0) * max_rot;
                            this.pieces[p].r = this.r0 + (Math.random() * (this.r1 - this.r0));
                            this.pieces[p].g = this.g0 + (Math.random() * (this.g1 - this.g0));
                            this.pieces[p].b = this.b0 + (Math.random() * (this.b1 - this.b0));
                            this.pieces[p].angle = 0.0;
                            p = this.max_num; //short cut drop
                    }
            }
    }
    this.particle.genExploDust(firework, this.num_dust, 2.0 * min_v, 2.0 * max_v);
}
 
explosionManager.prototype.update = function() {
    for(var p = 0; p < this.max_num; p++) {
        if(this.pieces[p].active) {
            var x = this.pieces[p].x * this.pixels2metres;
            var y = this.pieces[p].y * this.pixels2metres;
            this.pieces[p].vy += frameTimer.seconds * this.gravity;
            x += this.pieces[p].vx * frameTimer.seconds;
            y += this.pieces[p].vy * frameTimer.seconds;
            this.pieces[p].x = x * this.metres2pixels;
            this.pieces[p].y = y * this.metres2pixels;
            this.pieces[p].count += frameTimer.seconds;
            if(this.pieces[p].count > this.lifetime) {
                            this.pieces[p].count = this.lifetime;
                            this.pieces[p].active = false;
            }
            var frac = this.pieces[p].count / this.lifetime;
            var opacity = 1.0 - frac;
            this.pieces[p].angle += frameTimer.seconds * this.pieces[p].vr;
            if(this.pieces[p].angle > 2.0 * Math.PI) {
                            this.pieces[p].angle -= 2.0 * Math.PI;
            }
            graphics.requestDraw(false,
                 false,
                 this.isFace ? this.tex_face : this.tex_none,
                 this.pieces[p].x,
                 this.pieces[p].y,
                 this.dimension,
                 this.dimension,
                 this.pieces[p].angle,
                 this.depth_pieces + (p * 0.0001),
                 opacity * this.pieces[p].r, opacity * this.pieces[p].g, opacity * this.pieces[p].b,opacity,
                 0.0,
                 0.0,
                 1.0,
                 1.0);
        }
    }
}