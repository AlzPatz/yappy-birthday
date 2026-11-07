/*
textureDecimator.js :: Alex Paterson 2016
- A number of the fragmentation functions have been optimised
- with a lot of calculations pulled out to top level. However
- It makes following the code hard. I've saved an inefficient version
- that you probably should refer too if modyfying or finding bugs
*/

//there was an error where the y was messed up for world space. oit might not then work for the rot_y in generate fragments part
function textureDecimator(texture_name,
						  render_in_world,
						  is_screen_space,
						  x,
						  y,
						  width,
						  height,
						  angle,
						  depth,
						  num_div_x,
						  num_div_y,
						  b_r,
						  b_g,
						  b_b,
						  b_a
						  ) {
	this.texture = texture_name;
	this.renderInWorld = render_in_world;
	this.isWorldSpace = !is_screen_space;
	this.x = x;
	this.y = y;
	this.width = width;
	this.half_width = 0.5 * this.width;
	this.half_height = 0.5 * this.height;
	this.height = height;
	this.angle = angle;
	this.depth = depth;
	this.numDivX = num_div_x;
	this.numDivY = num_div_y;
	this.numfragments = this.numDivX * this.numDivY;
	this.fragments;	
	this.frag_w;
	this.frag_h;
	this.frag_half_w = 0.5 * this.frag_w;
	this.frag_half_h = 0.5 * this.frag_w;
	this.r = b_r;
	this.g = b_g;
	this.b = b_b;
	this.a = b_a;

	this.init_angle  = this.angle;
	this.rotDir = 1;
	this.numRots = 0;
	this.opacityMin = 0.0;
	this.opacityMax = 1.0;
	this.rot_frac_middle_still = 0.333333;

	//Function Objects
	this.internalScalar;
	this.fragIterator;
	this.fragStaggerer;
	this.opacityModifier;
	this.positionModifier;
	this.rotationModifier;

	//Helper 
	this.rndItOrder = new Int16Array(this.numfragments);
	this.rndx = new Float32Array(this.numfragments);
	this.rndy = new Float32Array(this.numfragments);

	this.generateFragments();
	this.row = new Int16Array(this.numfragments);
	this.col = new Int16Array(this.numfragments);
	this.generateRowColLookUps();

	//Memory Saving / Optimisation Calculations
	this.oneOverNumFrags = 1.0 / this.numfragments;
	this.oneOverNumDivX = 1.0 / this.numDivX;
	this.oneOverNumDivY = 1.0 / this.numDivY;
	this.diagonalDistance = Math.sqrt((this.numDivX * this.numDivX) + (this.numDivY * this.numDivY));
	this.cornerUnitX = this.numDivX / this.full_diagonal_dis;
	this.cornerUnitY = this.numDivY / this.full_diagonal_dis;
	this.halfNumDivX = 0.5 * this.numDivX;
	this.halfNumDivY = 0.5 * this.numDivY;
	this.diagonalDistanceCentre = Math.sqrt((0.25 * (this.numDivX * this.numDivX)) + (0.25 * (this.numDivY * this.numDivY)));
	this.centreUnitX = 0.5 * this.numDivX / this.diagonalDistanceCentre;
	this.centreUnitY = 0.5 * this.numDivY / this.diagonalDistanceCentre;
	this.oneOverDiagDisCentre = 1.0 / this.diagonalDistanceCentre;
	this.halfOneOverDiagDisCentre = 0.5 * this.oneOverDiagDisCentre;
	this.setNumOverlapPeriods(4);
}

textureDecimator.prototype.setNumOverlapPeriods = function (numOverlapPeriods) {
	this.overlap_num_periods = numOverlapPeriods;
	this.overlapPeriod_EvenSpacing = 1.0 / (this.numfragments + this.overlap_num_periods - 1);
	this.overlapPeriod_Rows = 1.0 / (this.numDivY + this.overlap_num_periods - 1);
	this.overlapPeriod_Cols = 1.0 / (this.numDivX + this.overlap_num_periods - 1);
	this.extraX = this.overlap_num_periods * this.cornerUnitX;
	this.extraY = this.overlap_num_periods * this.cornerUnitY;
	this.distanceExtra = Math.sqrt((this.extraX * this.extraX)+(this.extraY * this.extraY)); 
	this.diagonalDistanceExtra = this.diagonalDistance + this.distanceExtra;
	this.extraDivisor = (this.extraX + 1.0) * (this.extraY + 1.0);
	this.extraX_Spherical = this.overlap_num_periods * this.centreUnitX;
	this.extraY_Spherical = this.overlap_num_periods * this.centreUnitY;
	this.distanceExtra_Spherical = Math.sqrt((this.extraX_Spherical * this.extraX_Spherical)+(this.extraY_Spherical * this.extraY_Spherical)); 
	this.diagonalDistanceCentreOverlap = this.diagonalDistanceCentre + this.distanceExtra_Spherical;
	this.oneOverDiagonalDistanceCentreOverlap = 1.0 / this.diagonalDistanceCentreOverlap;
	this.halfOneOverDiagDisCenOverlap = 0.5 * this.oneOverDiagonalDistanceCentreOverlap;
	this.sphericalOverlapDivisor = this.oneOverDiagonalDistanceCentreOverlap + this.overlap_num_periods;
}

textureDecimator.prototype.initialiseAnimation = function(	internal_scalar, 
															order_iterator,
															frag_staggering,
															num_overlap_periods,
															opacity_modifier,
															opacity_min,
															opacity_max,
															rotation_modifier,
															rot_direction,
															num_rots,
															position_modifier,
															move_distance
															) {
	this.setNumOverlapPeriods(num_overlap_periods);
	switch(internal_scalar) {
		case "SCALAR_LINEAR":
			this.internalScalar = decFuncs.intScale_Linear;
		break;
		case "SCALAR_QUAD_IN":
			this.internalScalar = decFuncs.intScale_QuadraticIn;
		break;
		case "SCALAR_QUAD_OUT":
			this.internalScalar = decFuncs.intScale_QuadraticOut;
		break;
		case "SCALAR_SIN_WAVE":
			this.internalScalar = decFuncs.intScale_SinWave;
		break;
		case "SCALAR_BULLET_TIME":
			this.internalScalar = decFuncs.intScale_BulletTime;
		break;
		default:
			console.log("Invalid Internal Scalar: " + internal_scalar + ", requested in texDecimator");
		break;
	}

	switch(order_iterator) {
		case "ITERATOR_ROW_FORWARDS":
			this.fragIterator = decFuncs.fragIt_RowForwards;
		break;
		case "ITERATOR_ROW_BACKWARDS":
			this.fragIterator = decFuncs.fragIt_RowBackwards;
		break;
		case "ITERATOR_COLUMN_FORWARDS":
			this.fragIterator = decFuncs.fragIt_ColFowards;
		break;
		case "ITERATOR_COLUMN_BACKWARDS":
			this.fragIterator = decFuncs.fragIt_ColBackwards;
		break;
		case "ITERATOR_RANDOM":
			this.fragIterator = decFuncs.fragIt_Random;
			this.generateRandomOrder();
		break;
		default:
			console.log("Invalid Order Iterator: " + order_iterator + ", requested in tex Decimator");
		break;
	}

	switch(frag_staggering) {
		case "STAGGERING_TOGETHER" :
			this.fragStaggerer = decFuncs.fragSt_AllTogether;
		break;
		case "STAGGERING_EVEN_SPACE_SEPERATE":
			this.fragStaggerer = decFuncs.fragSt_EvenlySpaced_Seperate;
		break;
		case "STAGGERING_ROW_SIZE_GROUP_SEPERATE":
			this.fragStaggerer = decFuncs.fragSt_Rows_Seperate;
		break;
		case "STAGGERING_COLUMN_SIZE_GROUP_SEPERATE":
			this.fragStaggerer = decFuncs.fragSt_Columns_Seperate;
		break;
		case "STAGGERING_CORNER_SEPERATE":
			this.fragStaggerer = decFuncs.fragSt_CornerForward_Seperate;
		break;
		case "STAGGERING_SPHERICAL_OUT_SEPERATE":
			this.fragStaggerer = decFuncs.fragSt_SphericalOut_Seperate;
		break;
		case "STAGGERING_SPHERICAL_IN_SEPERATE":
			this.fragStaggerer = decFuncs.fragSt_SphericalIn_Seperate;
		break;
		case "STAGGERING_EVEN_SPACE_OVERLAP":
			this.fragStaggerer = decFuncs.fragSt_EvenlySpaced_Overlap;
		break;
		case "STAGGERING_ROW_SIZE_GROUP_OVERLAP":
			this.fragStaggerer = decFuncs.fragSt_Rows_Overlap;
		break;
		case "STAGGERING_COLUMN_SIZE_GROUP_OVERLAP":
			this.fragStaggerer = decFuncs.fragSt_Columns_Overlap;
		break;
		case "STAGGERING_CORNER_OVERLAP" :
			this.fragStaggerer = decFuncs.fragSt_CornerForward_Overlap;
		break;
		case "STAGGERING_SPHERICAL_OUT_OVERLAP":
			this.fragStaggerer = decFuncs.fragSt_SphericalOut_Overlap;
		break;
		case "STAGGERING_SPHERICAL_IN_OVERLAP":
			this.fragStaggerer = decFuncs.fragSt_SphericalIn_Overlap;
		break;
		default:
			console.log("Invalid Frag Staggerer: " + frag_staggering + ", requested in Texture Decimator");
		break;
	}

	this.opacityMin = opacity_min;
	this.opacityMax = opacity_max;
	switch(opacity_modifier) {
		case "OPACITY_CONSTANT_FULL":
			this.opacityModifier = decFuncs.modOp_Constant;
		break;
		case "OPACITY_LINEAR_IN":
			this.opacityModifier = decFuncs.modOp_LinearIn;
		break;
		case "OPACITY_LINEAR_OUT":
			this.opacityModifier = decFuncs.modOp_LinearOut;
		break;
		case "OPACITY_QUAD_IN":
			this.opacityModifier = decFuncs.modOp_QuadIn;
		break;
		case "OPACITY_INVERT_QUAD_IN":
			this.opacityModifier = decFuncs.modOp_InvertQuadIn;
		break;
		case "OPACITY_QUAD_OUT":
			this.opacityModifier = decFuncs.modOp_QuadOut;
		break;
		case "OPACITY_INVERT_QUAD_OUT":
			this.opacityModifier = decFuncs.modOp_InvertQuadOut;
		break;
		case "OPACITY_CUBE_IN":
			this.opacityModifier = decFuncs.modOp_CubeIn;
		break;
		case "OPACITY_INVERT_CUBE_IN":
			this.opacityModifier = decFuncs.modOp_InvertCubeIn;
		break;
		case "OPACITY_CUBE_OUT":
			this.opacityModifier = decFuncs.modOp_CubeOut;
		break;
		case "OPACITY_INVERT_CUBE_OUT":
			this.opacityModifier = decFuncs.modOp_InvertCubeOut;
		break;
		case "OPACITY_INSTANT_ON":
			this.opacityModifier = decFuncs.modOp_InstantOn;
		break;
		case "OPACITY_INSTANT_OFF":
			this.opacityModifier = decFuncs.modOp_InstantOff;
		break;
		default:
			console.log("Invalid Opacity Modifier: " + opacity_modifier + ", provided in Texture Decimator");
		break;
	}

	this.rotDir = rot_direction;
	this.numRots = num_rots;;
	switch(rotation_modifier) {
		case "ROTATION_NONE":
			this.rotationModifier = decFuncs.modRt_none;
		break;
		case "ROTATION_LINEAR":
			this.rotationModifier = decFuncs.modRt_rotate;
		break;
		case "ROTATION_PAUSE_MIDDLE":
			this.rotationModifier = decFuncs.modRt_stillmiddle;
		break;
		default:
			console.log("Invalid Rotation Modifier: " + rotation_modifier + ", provided in Texture Decimator");
		break;
	}

	this.moveDistance = move_distance;
	switch(position_modifier) {
		case "MOTION_STATIONARY":
			this.positionModifier = decFuncs.ModPos_Stationary;
		break;
		case "MOTION_UP":
			this.positionModifier = decFuncs.ModPos_up;
		break;
		case "MOTION_DOWN":
			this.positionModifier = decFuncs.ModPos_down;
		break;
		case "MOTION_LEFT":
			this.positionModifier = decFuncs.ModPos_left;
		break;
		case "MOTION_RIGHT":
			this.positionModifier = decFuncs.ModPos_right;
		break;
		case "MOTION_SPHERICAL_IN":
			this.positionModifier = decFuncs.ModPos_sphericalIn;
		break;
		case "MOTION_SPHERICAL_OUT":
			this.positionModifier = decFuncs.ModPos_sphericalOut;
		break;
		case "MOTION_RANDOM_IN":
			this.positionModifier = decFuncs.ModPos_randomIn;
			this.generateRandomDirections();
		break;
		case "MOTION_RANDOM_OUT":
			this.positionModifier = decFuncs.ModPos_randomOut;
			this.generateRandomDirections();
		break;
		default:
			console.log("Invalid Move Modifier: " + position_modifier + ", provided in Texture Decimator");
		break;
	}
}

textureDecimator.prototype.drawAnimation = function(f) {
	if(f < 0.0)
		f = 0.0;
	if(f > 1.0)
		f = 1.0;
	f = this.internalScalar(f);
	for(var m = 0; m < this.numfragments; m++) {
			var n = this.fragIterator(m, this);
			var t = this.fragStaggerer(f, m, this);
			var opacity = this.opacityModifier(t);
			this.positionModifier(t, this.fragments[n], this);
			this.rotationModifier(t, this.fragments[n], this);
			this.drawAFragment(this.fragments[n], this.border, this.r, this.g, this.b, this.a, opacity);
	}
}

textureDecimator.prototype.generateFragments = function() {
	this.fragments = [];
	this.numfragments = 0;
	this.frag_w = this.width / this.numDivX;
	this.frag_h = this.height / this.numDivY;
	var top_left_rel_y;
	var top_left_rel_x = -(0.5 * (this.numDivX * this.frag_w));
	if(this.isWorldSpace) {
		top_left_rel_y = 0.5 * (this.numDivY * this.frag_h);
	}else {
		top_left_rel_y = -(0.5 * (this.numDivY * this.frag_h));
	}
	
	var t_del_x = 1.0 / this.numDivX;
	var t_del_y = 1.0 / this.numDivY;
	var middle_x = 0.5 * this.numDivX;
	var middle_y = 0.5 * this.numDivY;
	for(var y = 0; y < this.numDivY; y++){
		for(var x = 0; x < this.numDivX; x++) {
			var unit_x = x - middle_x;
			var unit_y = y - middle_y;
			var length = Math.sqrt((unit_x * unit_x)+(unit_y * unit_y));
			unit_x /= length;
			unit_y /= length;
			var no_rot_x = top_left_rel_x + ((x + 0.5) * this.frag_w);
			var no_rot_y;
			if(this.isWorldSpace) {
				no_rot_y = top_left_rel_y - ((y + 0.5) * this.frag_h);	
			}
			else {
				no_rot_y = top_left_rel_y + ((y + 0.5) * this.frag_h);	
			} 
			var rot_x = (no_rot_x * Math.cos(this.angle)) - (no_rot_y * Math.sin(this.angle));
			var rot_y = (no_rot_y * Math.cos(this.angle)) + (no_rot_x * Math.sin(this.angle));
			this.fragments[this.numfragments] = new fragment(
								  x,
								  y,
								  rot_x + this.x,
								  rot_y + this.y,
								  this.frag_w,
								  this.frag_h,
								  this.angle,
								  x * t_del_x, 
								  y * t_del_y,
								  (x + 1) * t_del_x,
								  (y + 1) * t_del_y,
								  this.depth + (this.numfragments * 0.0001),
								  unit_x,
								  unit_y
										);
			this.numfragments++;		  	
		}
	}
}


//BIG PROBLEM HERE WITH THE RENDER IN WORLD STUFF PARTICULARLY AT THE END
textureDecimator.prototype.drawAFragment = function(frag, draw_border, r, g, b, a, opacity) {
	if(!this.renderInWorld && this.isWorldSpace) {
		console.log("Warning, asking for incompatible render combination for decimator (GUI draw in World Space)");
		return;
	}
	if(this.renderInWorld) {
			graphics.requestDraw(
				false, 
				!this.isWorldSpace, 
				this.texture, 
				frag.x, 
				frag.y, 
				frag.w, 
				frag.h, 
				frag.angle, 
				frag.d, 
				opacity, 
				opacity, 
				opacity, 
				opacity, 
				frag.x0, 
				frag.y0, 
				frag.x1, 
				frag.y1
			);
	}
	else {
			graphics.requestDrawGUI(
				this.texture, 
				frag.x, 
				frag.y, 
				frag.w, 
				frag.h, 
				frag.angle, 
				frag.d, 
				opacity, 
				opacity, 
				opacity, 
				opacity, 
				frag.x0, 
				frag.y0, 
				frag.x1, 
				frag.y1
			);
	}
}

textureDecimator.prototype.generateRandomOrder = function() {
	for(var n = 0; n < this.numfragments; n++) {
		this.rndItOrder[n] = -1;
	}
	for(var m = 0; m < this.numfragments; m++) {
		var pass = false;
		var c = Math.floor(Math.random() * this.numfragments);
		while(!this.pass){
			if(c >= this.numfragments) {
				c = 0;
			}
			if(this.rndItOrder[c] == -1) {
				this.rndOrderIt[c] = m;
				this.pass = true;
			} 
			else {
				c++;
			}
		}
	}
}

textureDecimator.prototype.generateRandomDirections = function() {
	for(var n = 0; n < this.numfragments; n++) {
		this.rndx[n] = 0.0;
		this.rndy[n] = 0.0;
	}
	for(var m = 0; m < this.numfragments; m++) {
		this.rndx[m] = -1.0 + (2.0 * Math.random());
		this.rndy[m] = -1.0 + (2.0 * Math.random());
		var len = Math.sqrt((this.rndx[m] * this.rndx[m])+(this.rndy[m] * this.rndy[m]));
		this.rndx[m] /= len;
		this.rndy[m] /= len;
	}
}

textureDecimator.prototype.generateRowColLookUps = function() {
	for(var n = 0; n < this.numfragments; n++) {
		this.row[n] = Math.floor(n / this.numDivX);
		this.col[n] = n - (this.row[n] * this.numDivX);
	}
}

//Pass through - we can only set one set of bullet time factors at a time.. it is not stored within the decimator object
textureDecimator.prototype.setGlobalBulletTimeFactors = function(timefrac_atmaxspeed,
																timefrac_accelerating,
																timefrac_atslowspeed,
																speedfrac_slowspeed) {
	decFuncs.setBulletTimeFactors(bt_timefrac_atMaxSpeed, 
							  bt_timefrac_accelerating,
							  bt_timefrac_atSlowSpeed,
							  bt_speedfrac_slowSpeed);
}

//Function Objects, slapping them all in an object in the global namespace for simply lazy
var decFuncs = new decimatorFunctionsObject();
//Creating this so that we can change thebullet time variables. but they are global for all decimators remember
decimatorFunctionsObject.prototype.setBulletTimeFactors = function(	timefrac_atmaxspeed,
													timefrac_accelerating,
													speedfrac_slowspeed) {

	this.bt_timefrac_atMaxSpeed = timefrac_atmaxspeed; //Combined start and end max speed periods
	this.bt_timefrac_accelerating = timefrac_accelerating; //Combined start and end deceleration
	this.bt_timefrac_atSlowSpeed = 1.0 - this.bt_timefrac_atMaxSpeed - this.bt_timefrac_accelerating;
	this.bt_speedfrac_slowSpeed = speedfrac_slowspeed; // Speed scalar for slow part
	this.bt_disCoveredByOneMaxPeriod = 0.5 * this.bt_timefrac_atMaxSpeed;
	this.bt_disCoveredByOneAccPeriod = 0.5 * this.bt_timefrac_accelerating * this.quadAccDisIntegrator(0.0, 1.0, this.bt_speedfrac_slowSpeed, 1.0);
	this.bt_disCoveredBySlowPeriod = this.bt_timefrac_atSlowSpeed * this.bt_speedfrac_slowSpeed;
	this.bt_disCoveredByAll = (2.0 * this.bt_disCoveredByOneAccPeriod) +
								(2.0 * this.bt_disCoveredByOneMaxPeriod) +
								this.bt_disCoveredBySlowPeriod;
}

function decimatorFunctionsObject() {
	//Now we create all our function objects to use in the decimator itself

	//Internal Scaling
	this.intScale_Linear = function(f) {
		return f;
	}
	this.intScale_QuadraticIn = function(f) {
		return 1.0 - ((1.0 - f) * (1.0 - f))
	}
	this.intScale_QuadraticOut = function(f) {
		return f * f;
	}
	this.intScale_SinWave = function(f) {
		return 0.5 * (Math.sin(-(0.5 * Math.PI) + (f * Math.PI)) + 1)
	}

	//Bullet Time Section...

		//Assuming Max Speed

		//Speed = vmin + (t^2).(vmax-vmin)
		//Distance = vmin.t + (t^3).(vmax-vmin).(1/3)
		//if t -> 0 to 1
		//Distance = vmin + ((1/3).(vmax-vmin) - [0]
		//Finally scale this distance by the real time scalar... 
		this.quadAccDisIntegrator = function(tmin, tmax, vmin, vmax) {
			this.d1 = (tmax * vmin) + ((tmax* tmax* tmax) * (1.0/3.0) * (vmax-vmin));
			this.d0 = (tmin * vmin) + ((tmin* tmin* tmin) * (1.0/3.0) * (vmax-vmin));
			return this.d1 - this.d0;
		}
		//Function to help with the quadratic deceleration period..
		this.quadDecDisIntegrator = function(tmin, tmax, vmin, vmax) {
			return this.quadAccDisIntegrator(1.0 - tmax, 1.0 - tmin, vmin, vmax);
		}
		this.linearDisIntegrator = function(tmin, tmax, v) {
			return v * (tmax - tmin);
		}

	this.bt_timefrac_atMaxSpeed = 0.25; //Combined start and end max speed periods
	this.bt_timefrac_accelerating = 0.2; //Combined start and end deceleration
	this.bt_timefrac_atSlowSpeed = 1.0 - this.bt_timefrac_atMaxSpeed - this.bt_timefrac_accelerating;
	this.bt_speedfrac_slowSpeed = 0.01; // Speed scalar for slow part
	this.bt_disCoveredByOneMaxPeriod = 0.5 * this.bt_timefrac_atMaxSpeed;
	this.bt_disCoveredByOneAccPeriod = 0.5 * this.bt_timefrac_accelerating * this.quadAccDisIntegrator(0.0, 1.0, this.bt_speedfrac_slowSpeed, 1.0);
	this.bt_disCoveredBySlowPeriod = this.bt_timefrac_atSlowSpeed * this.bt_speedfrac_slowSpeed;
	this.bt_disCoveredByAll = (2.0 * this.bt_disCoveredByOneAccPeriod) +
								(2.0 * this.bt_disCoveredByOneMaxPeriod) +
								this.bt_disCoveredBySlowPeriod;



	this.intScale_BulletTime = function(f) {
		//Given the need for only having a function that takes one component
		//I have set up some additional tweak variables above (incl. helper functions)
		//Turning fraction of time into fraction of distance
		this.totalDis = 0.0;
		this.cont = true;
		
		//First Max Speed Period
		this.ptmin = 0;
		this.ptmax = 0.5 * decFuncs.bt_timefrac_atMaxSpeed;
		if(f < this.ptmax) {
			this.totalDis += (f / this.ptmax) * decFuncs.bt_disCoveredByOneMaxPeriod;
			this.cont = false;
		}
		else {
			this.totalDis += decFuncs.bt_disCoveredByOneMaxPeriod;
		}

		//First Decelerating Period
		if(this.cont) {
			this.ptmin = this.ptmax;
			this.ptmax = this.ptmin + (0.5 * decFuncs.bt_timefrac_accelerating);
			if(f < this.ptmax) {
				this.totalDis += (this.ptmax - this.ptmin) * decFuncs.quadDecDisIntegrator(0.0, (f - this.ptmin) / (this.ptmax - this.ptmin), decFuncs.bt_speedfrac_slowSpeed, 1.0);
				this.cont = false;
			}
			else {
				this.totalDis += decFuncs.bt_disCoveredByOneAccPeriod;
			}
		}

		//Slow Period
		if(this.cont) {
			this.ptmin = this.ptmax;
			this.ptmax = this.ptmin + decFuncs.bt_timefrac_atSlowSpeed;
			if(f < this.ptmax) {
				this.totalDis += decFuncs.bt_disCoveredBySlowPeriod * ((f - this.ptmin)/(this.ptmax - this.ptmin));
				this.cont = false;
			}
			else {
				this.totalDis += decFuncs.bt_disCoveredBySlowPeriod;
			}
		}

		if(this.cont) {
			this.ptmin = this.ptmax;
			this.ptmax = this.ptmin + (0.5 * decFuncs.bt_timefrac_accelerating);
			if(f < this.ptmax) {
				this.totalDis += (this.ptmax - this.ptmin) * decFuncs.quadAccDisIntegrator(0.0, (f - this.ptmin) / (this.ptmax - this.ptmin), decFuncs.bt_speedfrac_slowSpeed, 1.0);
				this.cont = false;
			}
			else {
				this.totalDis += decFuncs.bt_disCoveredByOneAccPeriod;
			}
		}

		if(this.cont) {
			this.ptmin = this.ptmax;
			this.ptmax = this.ptmin + 0.5 * decFuncs.bt_timefrac_atMaxSpeed;
			if(f < this.ptmax) {
				this.totalDis += ((f - this.ptmin)/(this.ptmax - this.ptmin)) * decFuncs.bt_disCoveredByOneMaxPeriod;
			}
			else {
				this.totalDis += decFuncs.bt_disCoveredByOneMaxPeriod;
			}
		}

		return this.totalDis / decFuncs.bt_disCoveredByAll;
	}

	//Fragment Order Iterators
	this.fragIt_RowForwards = function(n, decimator) {
		return n;
	}

	this.fragIt_RowBackwards = function(n, decimator) {
		return decimator.numfragments - 1 - n;
	}

	this.fragIt_ColForwards = function(n, decimator) {
		var ncols = Math.floor(n / decimator.height);
		var extra = n - (ncols * decimator.height);
		var x = ncols;
		var y = extra;
		return (y * decimator.width) + x;
	}

	this.fragIt_ColBackwards = function(n, decimator) {
		var m = decimator.numfragments - 1 -n;
		var ncols = Math.floor(m / decimator.height);
		var extra = m - (ncols * decimator.height);
		var x = ncols;
		var y = extra;
		return (y * decimator.width) + x;
	}

	this.fragIt_Random = function(n, decimator) {
		return decimator.rndItOrder[n];
	}

	//Fragment Staggering Functions
	this.fragSt_AllTogether = function(f, m, decimator) {
		return f;
	}
	
	this.fragSt_EvenlySpaced_Seperate = function(f, m, decimator) {
		var period = decimator.oneOverNumFrags;
		if(f < m * period)
			return 0.0;	
		if(f >= (m + 1) * period)
			return 1.0;
		return (f - (period * m)) / period;
	}

	this.fragSt_Rows_Seperate = function(f, m, decimator) {
		var period = decimator.oneOverNumDivY;
		var row = Math.floor(m * decimator.oneOverNumDivX);
		if(f < row * period) 
			return 0.0;
		if(f >= (row + 1) * period)
			return 1.0;
		return (f - (period * row)) / period;
	}

	this.fragSt_Columns_Seperate = function(f, m, decimator) {
		var period = decimator.oneOverNumDivX;
		var row = Math.floor(m * decimator.oneOverNumDivX);
		var col = m - (row * decimator.numDivX);
		if(f < col * period)
			return 0.0;
		if(f >= (col + 1) * period)
			return 1.0;
		return (f - (col * period)) / period;
	}

	this.fragSt_CornerForward_Seperate = function(f, m, decimator) {
		var row = decimator.row[m];
		var col = decimator.col[m];
		var point = f * decimator.diagonalDistance;
		var p_x = point * decimator.cornerUnitX;
		var p_y = point * decimator.cornerUnitY;
		var d_x = p_x - col;
		var d_y = p_y - row;

		if(d_x < 0.0 || d_y < 0.0) {
			return 0.0;
		}

		if(d_x > p_x + 1.0 && d_y > p_y + 1.0) {
			return 1.0;
		}

		var c_x = d_x;
		var c_y = d_y;
		if(c_x > 1.0) {
			c_x = 1.0;
		}
		if(c_y > 1.0) {
			c_y = 1.0;
		}
		return (c_x * c_y);
	}

	this.fragSt_SphericalOut_Seperate = function(f, m, decimator) {
		var row = decimator.row[m];
		var col = decimator.col[m];
		var delta_row = (row + 0.5) - decimator.halfNumDivY;
		var delta_col = (col + 0.5) - decimator.halfNumDivX;
		var point = f * decimator.diagonalDistanceCentre;
		var dis = Math.sqrt((delta_row * delta_row)+(delta_col * delta_col));
		if(point < dis - decimator.halfOneOverDiagDisCentre) {
			return 0.0;
		}
		if(point >= dis + decimator.halfOneOverDiagDisCentre) {
			return 1.0;
		}
		return (point - dis) / decimator.oneOverDiagDisCentre;
	}

	this.fragSt_SphericalIn_Seperate = function(f, m, decimator) {
		var row = decimator.row[m];
		var col = decimator.col[m];
		var delta_row = (row + 0.5) - decimator.halfNumDivY;
		var delta_col = (col + 0.5) - decimator.halfNumDivX;
		var point = decimator.diagonalDistanceCentre - (f * decimator.diagonalDistanceCentre);
		var dis = Math.sqrt((delta_row * delta_row)+(delta_col * delta_col));
		if(point < dis - decimator.halfOneOverDiagDisCentre) {
			return 1.0;
		}
		if(point >= dis + decimator.halfOneOverDiagDisCentre) {
			return 0.0;
		}
		return 1.0 - ((point - dis) / decimator.oneOverDiagDisCentre);
	}

	this.fragSt_EvenlySpaced_Overlap = function(f, m, decimator) {
		if(f < m * decimator.overlapPeriod_EvenSpacing)
			return 0.0;	
		if(f >= (m + decimator.overlap_num_periods) * decimator.overlapPeriod_EvenSpacing)
			return 1.0;
		return (f - (period * m)) / (decimator.overlap_num_periods * decimator.overlapPeriod_EvenSpacing);
	}

	this.fragSt_Rows_Overlap = function(f, m, decimator) {
		var row = decimator.row[m];
		if(f < row * decimator.overlapPeriod_Rows) 
			return 0.0;
		if(f >= (row + decimator.overlap_num_periods) * decimator.overlapPeriod_Rows)
			return 1.0;
		return (f - (decimator.overlapPeriod_Rows * row)) / (decimator.overlap_num_periods * decimator.overlapPeriod_Rows);
	}

	this.fragSt_Columns_Overlap = function(f, m, decimator) {
		var row = decimator.row[m];
		var col = decimator.col[m];
		if(f < col * decimator.overlapPeriod_Cols)
			return 0.0;
		if(f >= (col + decimator.overlap_num_periods) * decimator.overlapPeriod_Cols)
			return 1.0;
		return (f - (col * decimator.overlapPeriod_Cols)) / (decimator.overlap_num_periods * decimator.overlapPeriod_Cols);
	}

	this.fragSt_CornerForward_Overlap = function(f, m, decimator) {
		var row = decimator.row[m];
		var col = decimator.col[m];
		var point = f * decimator.diagonalDIstanceExtra;
		var p_x = point * decimator.cornerUnitX;
		var p_y = point * decimator.cornerUnitY;
		var d_x = p_x - col;
		var d_y = p_y - row;

		if(d_x < 0.0 || d_y < 0.0) {
			return 0.0;
		}

		if(d_x > decimator.extraX + 1.0 && d_y > decimator.extraY + 1.0) {
			return 1.0;
		}

		var c_x = d_x;
		var c_y = d_y;
		if(c_x > decimator.extraX + 1.0) {
			c_x = decimator.extraX + 1.0;
		}
		if(c_y > decimator.extraY + 1.0) {
			c_y = deciamtor.extraY + 1.0;
		}
		return (c_x * c_y) / decimator.extraDivisor;
	}

	this.fragSt_SphericalOut_Overlap = function(f, m, decimator) {
		var row = decimator.row[m];
		var col = decimator.col[m];
		var delta_row = (row + 0.5) - decimator.halfNumDivY;
		var delta_col = (col + 0.5) - decimator.halfNumDivX;

		var point = f * decimator.diagonalDistanceCentreOverlap;
		var dis = Math.sqrt((delta_row * delta_row)+(delta_col * delta_col));

		if(point < dis - decimator.halfOneOverDiagDisCenOverlap) {
			return 0.0;
		}

		if(point >= dis + decimator.halfOneOverDiagDisCenOverlap + decimator.overlap_num_periods) {
			return 1.0;
		}

		return (point - (dis - decimator.halfOneOverDiagDisCenOverlap)) / decimator.sphericalOverlapDivisor;
	}

	this.fragSt_SphericalIn_Overlap = function(f, m, decimator) {
		var row = decimator.row[m];
		var col = decimator.col[m];
		var delta_row = (row + 0.5) - decimator.halfNumDivY;
		var delta_col = (col + 0.5) - decimator.halfNumDivX;

		var point = decimator.diagonalDistanceCentreOverlap - (f * decimator.diagonalDistanceCentreOverlap);
		var dis = Math.sqrt((delta_row * delta_row)+(delta_col * delta_col));

		if(point < dis - decimator.halfOneOverDiagDisCenOverlap) {
			return 1.0;
		}

		if(point >= dis + decimator.halfOneOverDiagDisCenOverlap + decimator.overlap_num_periods) {
			return 0.0;
		}

		return 1.0 - ((point - (dis - decimator.halfOneOverDiagDisCenOverlap)) /  decimator.sphericalOverlapDivisor);
	}

	//Opacity Modifier Functions
	this.modOp_Constant = function(f) {
		return 1.0;
	}

	this.modOp_LinearIn = function(f) {
		return f;
	}

	this.modOp_LinearOut = function(f) {
		return 1.0 - decFuncs.modOp_LinearIn(f);
	}

	this.modOp_QuadIn = function(f) {
		return f * f;
	}

	this.modOp_QuadOut = function(f) {
		return 1.0 - decFuncs.modOp_QuadIn(f);
	}

	this.modOp_InvertQuadIn = function(f) {
		return 1.0 - decFuncs.modOp_QuadOut(f);
	}

	this.modOp_InvertQuadOut = function(f) {
		return 1.0 - decFuncs.modOp_QuadIn(f);
	}

	this.modOp_CubeIn = function(f) {
		return f * f * f;
	}

	this.modOp_CubeOut = function(f) {
		return 1.0 - decFuncs.modOp_QuadIn(f);
	}

	this.modOp_InvertCubeIn = function(f) {
		return 1.0 - decFuncs.modOp_CubeOut(f);
	}

	this.modOp_InvertCubeOut = function(f) {
		return 1.0 - decFuncs.modOp_CubeIn(f);
	}

	this.modOp_InstantOn = function(f) {
		if(f == 1.0) 
			return 1.0;
		return 0.0;
	}

	this.modOp_InstantOff = function(f) {
		if(f == 0.0) 
			return 1.0;
		return 0.0;
	}
	//Rotation Modifer Functions
	this.modRt_none = function(f, frag, decimator){
		//Nothing
		frag.angle = decimator.init_angle;
	}

	this.modRt_rotate = function(f, frag, decimator){
		//frag.angle = 90;
		frag.angle = decimator.init_angle + (decimator.rotDir * f * decimator.numRots * 360.0);
	}

	this.modRt_stillmiddle = function(f, frag, decimator){
		var s = 0.5 * this.numRots * 360.0; //rots in half the time
		var t = decimator.rot_frac_middle_still;
		var v = 0.0;
		var u = (2.0 * (s / t)) - v;
		var a = (v - u) / t;
		if(f <= decimator.rot_frac_middle_still) {
			frag.angle = decimator.init_angle + ((u * f) + (0.5 * a * (f * f)));
			return;
		}
		if(f >= (1.0 - decimator.rot_frac_middle_still)) {
			f -= (1.0 - decimator.rot_frac_middle_still);
			frag.angle = s + decimator.init_angle + ((v * f) + (0.5 * -a * (f * f)));
		}
		return; //if middle then still
	}

	//Position Modifier Functions
	this.ModPos_up = function(f, frag, decimator) {
		frag.y = frag.init_y + (f * decimator.moveDistance);
		return;
	}
	this.ModPos_down = function(f, frag, decimator) {
		frag.y = frag.init_y - (f * decimator.moveDistance);
		return;
	}
	this.ModPos_left = function(f, frag, decimator) {
		frag.x = frag.init_x - (f * decimator.moveDistance);
		return;
	}
	this.ModPos_right = function(f, frag, decimator) {
		frag.x = frag.init_x + (f * decimator.moveDistance);
		return;
	}

	this.ModPos_sphericalOut = function(f, frag, decimator) {
		frag.x = frag.init_x + (frag.spherical_unit_x * f * decimator.moveDistance);
		frag.y = frag.init_y + (frag.spherical_unit_y * f * decimator.moveDistance);
		return;
	}

	this.ModPos_sphericalIn = function(f, frag, decimator) {
		var c = 1.0 - f;
		decFuncs.ModPos_sphericalOut(c, frag, decimator);
		return;
	}

	this.ModPos_randomOut = function(f, frag, decimator) {
		var index = (frag.index_y * decimator.numDivX) + frag.index_x;
		frag.x = frag.init_x + (decimator.rndx[index] * f * decimator.moveDistance);
		frag.y = frag.init_y + (decimator.rndy[index] * f * decimator.moveDistance);
		return;
	}

	this.ModPos_randomIn = function(f, frag, decimator) {
		var c = 1.0 - f;
		decFuncs.ModPos_randomOut(c, frag, decimator);
		return;
	}

	this.ModPos_Stationary = function(f, frag, decimator) {
		frag.x = frag.init_x;
		frag.y = frag.init_y;
		return;
	}
}


function fragment(index_x,
				  index_y,
				  x,
				  y,
				  w,
				  h,
				  angle,
				  x0, 
				  y0,
				  x1,
				  y1,
				  depth,
				  spherical_unit_x,
				  spherical_unit_y
				  	) {
	this.index_x = index_x;
	this.index_y = index_y;
	this.spherical_unit_x = spherical_unit_x;
	this.spherical_unit_y = spherical_unit_y;
	this.init_x = x;
	this.x = x;
	this.init_y = y;
	this.y = y;
	this.w = w;
	this.h = h;
	this.init_angle = angle;
	this.x0 = x0;
	this.x1 = x1;
	this.y0 = y0;
	this.y1 = y1;
	this.d = depth;
	this.half_w = 0.5 * w;
	this.half_h = 0.5 * h;
}

