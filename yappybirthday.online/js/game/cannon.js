function cannon(main, logic, scene) {
        this.main = main;
        this.logic = logic;
        this.scene = scene;

        this.w = 128.0
        this.h = 128.0;

        this.ground_level = -300.0 + 60.0;
        this.x = 0.0;
        this.y = this.ground_level + (0.5 * this.h) + 10.0;
        this.xvel = 0.0;

        this.wheel_base = 96.0;
        this.wheel_radius = 18.0;
        this.wheel_rotation= 0.0;

        this.wheel_y = this.ground_level + this.wheel_radius;
        this.wheel_dimension = 2.0 * this.wheel_radius;

        this.min_x = this.main.cannon_min_x;
        this.max_x = this.main.cannon_max_x;

        this.dir = Math.random() > 0.5 ? -1 : 1;
        this.state = "moving";

        this.pause_count = 0.0;
        this.pause_time = 0.3;

        this.present_launch_delta_y = 20.0;

        this.launch_y = this.y + this.present_launch_delta_y;
        var maxd = (this.main.present_max_y - this.launch_y) * this.main.pixels_to_metres;
        var mind = (this.main.present_min_y - this.launch_y) * this.main.pixels_to_metres;
                       
        this.max_yspeed = Math.sqrt(2.0 * -this.main.present_gravity * maxd);
        this.min_yspeed = Math.sqrt(2.0 * -this.main.present_gravity * mind);

        this.ejections = [];
        this.max_num_ejections = 10;
        for(var e = 0; e < this.max_num_ejections;e++) {
                this.ejections[e] = new Object();
                this.ejections[e].active = false;
        }
        this.ejection_w = 70.0;
        this.ejection_h = 70.0;
        this.ejection_time = 1.0;
        this.ejection_depth = 0.42;

        this.RadiansToDegrees = 360.0 / (2.0 * Math.PI);
}

cannon.prototype.triggerEjectionCloud = function(x, y) {
    y += 96.0;
    for(var e = 0; e < this.max_num_ejections; e++) {
        if(!this.ejections[e].active) {
                this.ejections[e].active = true;
                this.ejections[e].count = 0.0;
                this.ejections[e].x = x;
                this.ejections[e].y = y;
                e = this.max_num_ejections;
        }
    }
}
 
cannon.prototype.init = function() {
    this.min_total_num_presents = Math.floor(this.main.target_num_presents / this.main.target_hit_ratio) + 1;
    this.av_spacing = this.main.target_time / this.min_total_num_presents;
    this.min_spacing = this.main.min_present_spacing_ratio * this.av_spacing;
    if(this.min_spacing > this.main.max_min_spacing) {
        this.min_spacing = this.main.max_min_spacing;
    }
    this.present_chance = 10.0 * (1.0 / (this.av_spacing - this.min_spacing));
    this.count_last_present = 0.0;
    this.change_count = 0.0;
    this.num_presents_fired = 0;
    this.x = 0.0;
}

cannon.prototype.updateEjections = function() {
    for(var e = 0; e < this.max_num_ejections; e++) {
        if(this.ejections[e].active) {
            this.ejections[e].count += frameTimer.seconds;
            if(this.ejections[e].count > this.ejection_time) {
                    this.ejections[e].count = this.ejection_time;
                    this.ejections[e].active = false;
            }
            var opacity = 1.0 - (this.ejections[e].count / this.ejection_time);
            graphics.requestDraw(false, 
                false, 
                "cannon_eject", 
                this.ejections[e].x, 
                this.ejections[e].y,
                this.ejection_w, 
                this.ejection_h, 
                0.0, 
                this.ejection_depth, 
                opacity,
                opacity,
                opacity,
                opacity,
                0.0, 
                0.0,
                1.0,
                1.0);
                }
    }
}
 
cannon.prototype.draw = function() {
        graphics.requestDraw(false, 
                false, 
                "cannon_base", 
                this.x, 
                this.y,
                this.w, 
                this.h, 
                0.0, 
                this.main.depth_cannon_base, 
                1.0,
                1.0,
                1.0,
                1.0,
                0.0, 
                0.0,
                1.0,
                1.0);
       
        this.wheel_rotation -= ((this.xvel * frameTimer.seconds) / this.wheel_radius) * this.RadiansToDegrees;

        this.wheel_l_x = this.x - (0.5 * this.wheel_base);
        this.wheel_r_x = this.x + (0.5 * this.wheel_base);

        graphics.requestDraw(false, 
                false, 
                "cannon_wheel", 
                this.wheel_l_x, 
                this.wheel_y,
                this.wheel_dimension, 
                this.wheel_dimension, 
                this.wheel_rotation, 
                this.main.depth_cannon_wheels, 
                1.0,
                1.0,
                1.0,
                1.0,
                0.0, 
                0.0,
                1.0,
                1.0);

        graphics.requestDraw(false, 
                false, 
                "cannon_wheel", 
                this.wheel_r_x, 
                this.wheel_y,
                this.wheel_dimension, 
                this.wheel_dimension, 
                this.wheel_rotation + 30.0, 
                this.main.depth_cannon_wheels, 
                1.0,
                1.0,
                1.0,
                1.0,
                0.0, 
                0.0,
                1.0,
                1.0);
}
 
cannon.prototype.update = function(fraction) {
        this.count_last_present += frameTimer.seconds;
        switch(this.state) {
                case "moving":
                        switch(this.dir) {
                                case 1:
                                        if(this.xvel < this.main.cannon_max_speed) {
                                                this.xvel += this.main.cannon_acc * frameTimer.seconds;
                                                if(this.xvel > this.main.cannon_max_speed) {   
                                                        this.xvel = this.main.cannon_max_speed;
                                                }
                                        }
                                        this.x += this.xvel * frameTimer.seconds;
                                        this.change_count += frameTimer.seconds;
                                        if(this.x >= this.max_x) {
                                                this.dir = -1;
                                                this.change_count = 0.0;
                                        }
                                        if(this.change_count > this.main.cannon_min_time_between_change_dir && Math.random() < this.main.cannon_change_dir_chance) {
                                                this.dir = -1;
                                                this.change_count = 0.0;                             
                                        }
                                        if(this.count_last_present > this.min_spacing && Math.random() < this.present_chance * frameTimer.seconds) {
                                                this.state = "firing";        
                                        }
                                        else {
                                                if(this.num_presents_fired < Math.floor(fraction * this.min_total_num_presents) + 1) {
                                                                this.state = "firing";
                                                }
                                        }
                                break;
                                case -1:
                                        if(this.xvel > -this.main.cannon_max_speed) {
                                                this.xvel -= this.main.cannon_acc * frameTimer.seconds;
                                                if(this.xvel < -this.main.cannon_max_speed) { 
                                                        this.xvel = -this.main.cannon_max_speed;
                                                }
                                        }
                                        this.x += this.xvel * frameTimer.seconds;
                                        this.change_count += frameTimer.seconds;
                                        if(this.x <= this.min_x) {
                                                this.dir = 1;
                                                this.change_count = 0.0;
                                        }
                                        if(this.change_count > this.main.cannon_min_time_between_change_dir && Math.random() < this.main.cannon_change_dir_chance) {
                                                this.dir = 1;
                                                this.change_count = 0.0;                             
                                        }
                                        if(this.count_last_present > this.min_spacing && Math.random() < this.present_chance * frameTimer.seconds) {
                                                this.state = "firing";        
                                        }
                                        else {
                                                if(this.num_presents_fired < Math.floor(fraction * this.min_total_num_presents) + 1) {
                                                        this.state = "firing";
                                                }
                                        }
                                break;
                        }
                break;
                case "firing":
                        if(this.xvel != 0.0) {
                                if(this.xvel > 0.0) {
                                        this.xvel -= this.main.cannon_acc * frameTimer.seconds;
                                        if(this.xvel < 0.0) {
                                                this.xvel == 0.0;
                                                this.fire();
                                        }
                                }
                                else {
                                        this.xvel += this.main.cannon_acc * frameTimer.seconds;
                                        if(this.xvel > 0.0) {
                                                this.xvel == 0.0;
                                                this.fire();
                                        }
                                }
                        }
                        else {
                                 this.fire();
                        }  
                        this.x += this.xvel * frameTimer.seconds;                                           
                break;  
                case "pausing":
                        this.pause_count += frameTimer.seconds;         
                        if(this.pause_count > this.pause_time) {
                                this.state = "moving";
                        }
                break;
        }
        this.draw();
        this.updateEjections();
}
 
cannon.prototype.fire = function() {
        this.pause_count = 0.0;
        this.count_last_present = 0.0;
        this.num_presents_fired++;
       
        var x = this.x;
        var y = this.launch_y;
        var type = Math.floor(Math.random() * 3.0);
        var vr = -360 + (Math.random() * 720.0);

        var vx = 0.0;
        var vy = this.min_yspeed + (Math.random() * (this.max_yspeed - this.min_yspeed));   

        this.scene.presentManager.createPresent(x, y, vx, vy, vr, type);
               
        this.triggerEjectionCloud(this.x, this.y);
        this.pause_count = 0.0;
        this.state = "pausing";
        sound.play("cannon");
}
