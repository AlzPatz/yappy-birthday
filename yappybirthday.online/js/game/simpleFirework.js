function simpleFirework(manager, index) {
        this.manager = manager;
        this.index = index;
}
 
simpleFirework.prototype.init = function(x, y, nx, ny, acc, index) {
        this.active = true;
        this.x = x;
        this.y = y;
        this.nx = nx;
        this.ny = ny;
        this.acc = acc;
        this.index = index;
       
        this.timer = 0.0;
        this.vx = 0.0;
        this.vy = 0.0;

        this.r = 0.25 + (0.75 * Math.random());
        this.g = 0.25 + (0.75 * Math.random());
        this.b = 0.25 + (0.75 * Math.random());
}

 
simpleFirework.prototype.update = function() {
        this.timer += frameTimer.seconds;
        var pop = false;
        if(this.timer >= this.manager.totalTime) {
                this.timer = this.manager.totalTime;
                pop = true;
        }
        var burn = true;
        if(this.timer > this.manager.burnTime) {
                burn = false;
        }
        var x = this.x * this.manager.pixels2metres;
        var y = this.y * this.manager.pixels2metres;

        if(this.vx != 0.0 || this.vy != 0.0) {
                var v = Math.sqrt((this.vx * this.vx) + (this.vy * this.vy));
                this.nx = this.vx / v;
                this.ny = this.vy / v;        
        }

        var ax = 0.0;
        var ay = this.manager.gravity;

        if(burn) {
                ax += this.nx * this.acc;
                ay += this.ny * this.acc;
        }
       
        this.vx += ax * frameTimer.seconds;
        this.vy += ay * frameTimer.seconds;

        x += this.vx * frameTimer.seconds;
        y += this.vy * frameTimer.seconds;

        this.x = x * this.manager.metres2pixels;
        this.y = y * this.manager.metres2pixels;

        if(burn)
                this.generateExhaust(this);

        if(this.active)
                this.draw();
        
        if(pop) {
                this.explode();
                this.active = false;
        }
}
 
simpleFirework.prototype.generateExhaust = function() {
        this.manager.particles.genExhaust(this);
}
 
simpleFirework.prototype.explode = function() {
        this.manager.explosions.trigger(this, this.manager.explo_min_v, this.manager.explo_max_v, this.manager.explo_max_rot);
}
 
simpleFirework.prototype.draw = function() {
        this.angle = -90.0 + (Math.atan2(this.ny, this.nx) * (180.0/Math.PI)); 
        graphics.requestDraw(false, 
                         false, 
                         "firework", 
                         this.x, 
                         this.y,
                         this.manager.fw_width, 
                         this.manager.fw_height, 
                         this.angle, 
                         this.manager.draw_depth + (0.001 * this.index), 
                         this.r, this.g, this.b, 1.0, 
                         0.0, 
                         0.0,
                         1.0,
                         1.0);
}
