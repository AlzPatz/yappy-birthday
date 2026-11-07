function fireworkManager(main, logic, particles, explosions) {
        this.main = main;
        this.logic = logic;
        this.particles = particles;
        this.explosions = explosions;
        this.max_num = 50;

        this.explo_min_v = 40.0;
        this.explo_max_v = 80.0;
        this.explo_max_rot = 10.0;
}
 
fireworkManager.prototype.init = function(origin_x, origin_y, target_left, target_top, target_right, target_bottom, pixelsToMetres, isBackGround, fwLen, burntime, totaltime, firework_chance, gravity, draw_depth) {
        this.origin_x = origin_x;
        this.origin_y = origin_y;
        this.target_left = target_left;
        this.target_right = target_right;
        this.target_top = target_top;
        this.target_bottom = target_bottom;
        this.pixels2metres = pixelsToMetres;
        this.metres2pixels = 1.0 / this.pixels2metres;
        this.isBackground = isBackGround;
        this.fwLen = fwLen;
        this.burnTime = burntime;
        this.totalTime = totaltime;
        this.gravity = gravity;
        this.draw_depth = draw_depth;

        this.top_left_x = this.target_left;
        this.top_left_y = this.target_top;
        this.target_width = this.target_right - this.target_left;
        this.target_height = this.target_top - this.target_bottom;
       
        this.fireworks = [];
        for(var f = 0; f < this.max_num; f++) {
                this.fireworks[f] = new simpleFirework(this, f);
                this.fireworks[f].active = false;
        }             
        this.chance = firework_chance;
        this.len2width = 50.0 / 110.0;
        this.fw_width = this.len2width * this.fwLen;
        this.fw_height = (1.0 / this.len2width) * this.fwLen;
}
 
fireworkManager.prototype.generateFirework = function() {
        var index = -1;
        for(var f = 0; f < this.max_num; f++) {
                if(!this.fireworks[f].active) {
                        index = f;
                        f = this.max_num;
                }
        }
        if(index == -1)
                return;

        var target_x = this.target_left + (Math.random() * this.target_width);
        var target_y = this.target_bottom + (Math.random() * this.target_height);
       
        var dx = target_x - this.origin_x;
        var dy = target_y - this.origin_y;

        dx *= this.pixels2metres;
        dy *= this.pixels2metres;

        var len = Math.sqrt((dx * dx) + (dy * dy));

        var nx = dx / len;
        var ny = dy / len;

        //Calculate what net vertical burn will get to y height in burn time
        var vert_acc = (2.0 * dy) / (this.burnTime * this.burnTime);
        var vert_comp = vert_acc - this.gravity;
        var acc = (vert_comp / ny);

        acc *= 0.5; //hack..         

        this.fireworks[index].init(this.origin_x, this.origin_y, nx, ny, acc, index);
        if(this.explosions.isFace) {
                sound.play("firework_launch");
        }
        else {
                sound.play("firework_launch_quiet");
        }
}
 
fireworkManager.prototype.update = function() {
        if(Math.random() < this.chance) {
                this.generateFirework();
        }
        for(var f = 0; f < this.max_num; f++) {
                if(this.fireworks[f].active)
                        this.fireworks[f].update();
        }
}
 